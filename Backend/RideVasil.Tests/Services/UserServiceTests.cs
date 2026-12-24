using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;

namespace RideVasil.Tests.Services
{
    // Unit tests for UserService: registering, logging in, refresh tokens, changing the password
    // and the start-up admin account.
    public class UserServiceTests
    {
        private const string AnaPassword = "Secret123";

        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
        private readonly IAccountEmailService _accountEmails = Substitute.For<IAccountEmailService>();
        private readonly IRatingService _ratingService = Substitute.For<IRatingService>();
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IAccountClosureService _accountClosure = Substitute.For<IAccountClosureService>();
        private readonly IFileStorage _files = Substitute.For<IFileStorage>();
        private readonly UserService _service;
        private readonly User _ana;

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public UserServiceTests()
        {
            // the JWT settings the service reads (a test-only key, 64 characters)
            var configuration = Substitute.For<IConfiguration>();
            configuration["Jwt:Key"].Returns("test-signing-key-that-is-long-enough-for-hmac-sha256-0123456789");
            configuration["Jwt:Issuer"].Returns("RideVasilAPI");
            configuration["Jwt:Audience"].Returns("RideVasilClient");
            configuration["Jwt:ExpireMinutes"].Returns("60");

            _service = new UserService(
                _users,
                configuration,
                _ratingService,
                _rides,
                _requests,
                _refreshTokens,
                _accountClosure,
                _accountEmails,
                _files,
                _clock);

            _ana = new User
            {
                Id = Guid.NewGuid(),
                Name = "Ana",
                LastName = "Petrova",
                Email = "ana@example.com",
                // BCrypt is slow ON PURPOSE (that's what makes stolen hashes hard to crack). For the test
                // user the lowest strength (work factor 4) is enough and keeps every test fast; the app
                // itself still uses the full strength when it hashes passwords.
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(AnaPassword, workFactor: 4),
                Role = UserRole.User
            };
            _users.GetByEmailAsync("ana@example.com").Returns(_ana);
            _users.GetByIdAsync(_ana.Id).Returns(_ana);
        }

        private static string Sha256(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private Task<LoginResponse?> LoginAna(string password = AnaPassword) =>
            _service.LoginAsync(new UserLoginRequest { Email = "ana@example.com", Password = password });

        private static UserRegisterRequest NewRegistration(string email = "marko@example.com") => new()
        {
            Name = "Marko",
            LastName = "Stojanov",
            Email = email,
            Password = "Secret123",
            Phone = "070 123 456",
            Gender = Gender.Male,
            DateOfBirth = new DateTime(1995, 5, 20)
        };

        // ================================================================== registering

        [Fact]
        public async Task Registering_saves_the_user_with_a_hashed_password_and_sends_the_confirmation_email()
        {
            await _service.RegisterAsync(NewRegistration("  Marko@Example.com "));

            await _users.Received(1).AddAsync(Arg.Is<User>(u =>
                u.Email == "marko@example.com" &&                          // cleaned up
                u.PasswordHash != "Secret123" &&                           // never plain text
                BCrypt.Net.BCrypt.Verify("Secret123", u.PasswordHash) &&   // but it is the right password
                !u.EmailConfirmed));                                       // not confirmed yet
            await _accountEmails.Received(1).SendConfirmationToNewUserAsync(Arg.Is<User>(u => u.Email == "marko@example.com"));
        }

        [Fact]
        public async Task An_email_that_is_already_registered_is_refused()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RegisterAsync(NewRegistration("ana@example.com")));

            Assert.Equal("User already exists", ex.Message);
            await _users.DidNotReceive().AddAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Invalid_registration_details_are_refused_before_saving()
        {
            var request = NewRegistration();
            request.Password = "weak";

            await Assert.ThrowsAsync<BadRequestException>(() => _service.RegisterAsync(request));
            await _users.DidNotReceive().AddAsync(Arg.Any<User>());
        }

        // ================================================================== logging in

        [Fact]
        public async Task Logging_in_returns_a_jwt_with_the_user_id_and_role_and_a_refresh_token()
        {
            var response = await LoginAna();

            Assert.NotNull(response);
            Assert.Equal("User", response!.Role);

            // the JWT is a signed token; reading it shows what is inside
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);
            Assert.Equal(_ana.Id.ToString(), jwt.Claims.Single(c => c.Type.EndsWith("nameidentifier")).Value);
            Assert.Equal("User", jwt.Claims.Single(c => c.Type.EndsWith("role")).Value);
            Assert.Equal(Now.AddMinutes(60), jwt.ValidTo);              // valid for Jwt:ExpireMinutes

            // only the hash of the refresh token is stored, valid for 30 days
            Assert.False(string.IsNullOrEmpty(response.RefreshToken));
            await _refreshTokens.Received(1).AddAsync(Arg.Is<RefreshToken>(t =>
                t.UserId == _ana.Id &&
                t.TokenHash == Sha256(response.RefreshToken) &&
                t.ExpiresAt == Now.AddDays(30)));
        }

        [Fact]
        public async Task A_wrong_password_and_an_unknown_email_get_the_same_answer()
        {
            // both null: the login page can't tell which emails exist
            Assert.Null(await LoginAna("Wrong-pass1"));
            Assert.Null(await _service.LoginAsync(new UserLoginRequest { Email = "nobody@example.com", Password = AnaPassword }));
        }

        [Fact]
        public async Task A_deleted_account_cant_log_in()
        {
            _ana.IsDeleted = true;

            Assert.Null(await LoginAna());
        }

        [Fact]
        public async Task A_suspended_account_is_refused_after_the_right_password()
        {
            _ana.IsSuspended = true;

            var ex = await Assert.ThrowsAsync<ForbiddenException>(() => LoginAna());
            Assert.Equal("This account has been suspended. Please contact Ride Fixer support.", ex.Message);
        }

        [Fact]
        public async Task A_temporary_suspension_says_until_when()
        {
            _ana.IsSuspended = true;
            _ana.SuspendedUntil = Now.AddDays(3);

            var ex = await Assert.ThrowsAsync<ForbiddenException>(() => LoginAna());
            Assert.StartsWith("This account is suspended until 14 Nov 2026", ex.Message);
        }

        [Fact]
        public async Task An_ended_suspension_is_lifted_when_logging_in()
        {
            _ana.IsSuspended = true;
            _ana.SuspendedUntil = Now.AddDays(3);
            _clock.Advance(TimeSpan.FromDays(3) + TimeSpan.FromMinutes(1));

            var response = await LoginAna();

            Assert.NotNull(response);
            Assert.False(_ana.IsSuspended);
            Assert.Null(_ana.SuspendedUntil);
            await _users.Received(1).UpdateAsync(_ana);
        }

        // ================================================================== refresh tokens

        // a refresh token as it would be stored after logging in
        private RefreshToken StoreRefreshToken(string token, Action<RefreshToken>? change = null)
        {
            var stored = new RefreshToken { Id = Guid.NewGuid(), UserId = _ana.Id, TokenHash = Sha256(token), ExpiresAt = Now.AddDays(30) };
            change?.Invoke(stored);
            _refreshTokens.GetByHashAsync(stored.TokenHash).Returns(stored);
            _refreshTokens.TryRevokeAsync(stored.Id).Returns(true);
            return stored;
        }

        [Fact]
        public async Task A_valid_refresh_token_gives_new_tokens_and_is_used_up()
        {
            var stored = StoreRefreshToken("OLD-TOKEN");

            var response = await _service.RefreshAsync("OLD-TOKEN");

            Assert.NotNull(response);
            Assert.NotEqual("OLD-TOKEN", response!.RefreshToken);              // a new one (rotation)
            await _refreshTokens.Received(1).TryRevokeAsync(stored.Id);         // the old one is used up
        }

        [Fact]
        public async Task An_unknown_refresh_token_is_refused()
        {
            Assert.Null(await _service.RefreshAsync("NOT-A-REAL-TOKEN"));
        }

        [Fact]
        public async Task An_expired_or_revoked_refresh_token_is_refused()
        {
            StoreRefreshToken("EXPIRED", t => t.ExpiresAt = Now.AddMinutes(-1));
            StoreRefreshToken("REVOKED", t => t.RevokedAt = Now.AddHours(-2));

            Assert.Null(await _service.RefreshAsync("EXPIRED"));
            Assert.Null(await _service.RefreshAsync("REVOKED"));
        }

        [Fact]
        public async Task If_two_requests_use_the_same_refresh_token_only_one_wins()
        {
            var stored = StoreRefreshToken("RACE");
            _refreshTokens.TryRevokeAsync(stored.Id).Returns(false);   // another request revoked it first

            Assert.Null(await _service.RefreshAsync("RACE"));
            await _refreshTokens.DidNotReceive().AddAsync(Arg.Any<RefreshToken>());
        }

        [Fact]
        public async Task A_suspended_user_gets_no_new_tokens()
        {
            StoreRefreshToken("TOKEN");
            _ana.IsSuspended = true;

            Assert.Null(await _service.RefreshAsync("TOKEN"));
        }

        // ================================================================== changing the password

        private Task ChangePassword(string current, string next) =>
            _service.ChangePasswordAsync(_ana.Id, new ChangePasswordRequest { CurrentPassword = current, NewPassword = next });

        [Fact]
        public async Task Changing_the_password_saves_the_new_hash_and_logs_out_other_devices()
        {
            await ChangePassword(AnaPassword, "Brand-new9");

            Assert.True(BCrypt.Net.BCrypt.Verify("Brand-new9", _ana.PasswordHash));
            await _users.Received(1).UpdateAsync(_ana);
            await _refreshTokens.Received(1).RevokeAllForUserAsync(_ana.Id);
        }

        [Fact]
        public async Task A_wrong_current_password_is_refused()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => ChangePassword("Wrong-pass1", "Brand-new9"));

            Assert.Equal("Current password is incorrect", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task The_new_password_must_be_different()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => ChangePassword(AnaPassword, AnaPassword));
            Assert.Equal("The new password must be different from the current one", ex.Message);
        }

        [Fact]
        public async Task A_weak_new_password_is_refused()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => ChangePassword(AnaPassword, "weak"));
            Assert.Equal("New password must be 8-100 characters and include a letter and a number", ex.Message);
        }

        // ================================================================== the start-up admin (Admin:Email)

        [Fact]
        public async Task The_first_admin_is_created_when_no_admin_exists()
        {
            var result = await _service.EnsureAdminAccountAsync(" admin@ridefixer.mk ", "Admin-Pass-123");

            Assert.Equal("Admin account admin@ridefixer.mk created", result);
            await _users.Received(1).AddAsync(Arg.Is<User>(u =>
                u.Email == "admin@ridefixer.mk" && u.Role == UserRole.Admin && u.EmailConfirmed &&
                BCrypt.Net.BCrypt.Verify("Admin-Pass-123", u.PasswordHash)));
        }

        [Fact]
        public async Task No_extra_admin_is_created_when_admins_already_exist()
        {
            _users.CountActiveAdminsAsync().Returns(2);

            var result = await _service.EnsureAdminAccountAsync("another@ridefixer.mk", "Admin-Pass-123");

            Assert.Contains("skipped", result);
            await _users.DidNotReceive().AddAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task A_normal_users_account_is_never_turned_into_an_admin()
        {
            var result = await _service.EnsureAdminAccountAsync("ana@example.com", "Admin-Pass-123");

            Assert.Equal("Admin account not created: ana@example.com already belongs to a regular user", result);
            Assert.Equal(UserRole.User, _ana.Role);
            await _users.DidNotReceive().AddAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task The_admin_password_must_be_at_least_8_characters()
        {
            var result = await _service.EnsureAdminAccountAsync("admin@ridefixer.mk", "short");

            Assert.Equal("Admin account not created: Admin:Password must be at least 8 characters", result);
            await _users.DidNotReceive().AddAsync(Arg.Any<User>());
        }

        // ================================================================== profile picture

        // the first bytes of a real PNG file: the type is detected from these, not from the file name
        private static readonly byte[] PngBytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };

        private Task<string> UploadPicture(byte[] bytes, long? length = null) =>
            _service.ChangeProfilePictureAsync(_ana.Id, new MemoryStream(bytes), length ?? bytes.Length);

        [Fact]
        public async Task The_shared_demo_accounts_cannot_change_their_picture()
        {
            var demo = new User { Id = RideVasil.Services.Demo.DemoPeople.Ana.Id, Name = "Ana" };
            _users.GetByIdAsync(demo.Id).Returns(demo);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _service.ChangeProfilePictureAsync(demo.Id, new MemoryStream(PngBytes), PngBytes.Length));

            await _files.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!);
        }

        [Fact]
        public async Task Login_without_a_password_works_for_the_demo_accounts_only()
        {
            var demo = new User { Id = RideVasil.Services.Demo.DemoPeople.Marko.Id, Name = "Marko", Email = "marko.demo@ridefixer.example" };
            _users.GetByIdAsync(demo.Id).Returns(demo);

            Assert.NotNull(await _service.LoginToDemoAsync(demo.Id));
            await Assert.ThrowsAsync<ForbiddenException>(() => _service.LoginToDemoAsync(_ana.Id));

            demo.IsSuspended = true;
            Assert.Null(await _service.LoginToDemoAsync(demo.Id));
        }

        [Fact]
        public async Task A_new_picture_is_saved_and_only_then_the_old_one_deleted()
        {
            _ana.ProfilePictureUrl = "/uploads/old.png";
            _files.SaveAsync(Arg.Any<Stream>(), ".png").Returns("/uploads/new.png");

            var url = await UploadPicture(PngBytes);

            Assert.Equal("/uploads/new.png", url);
            Assert.Equal("/uploads/new.png", _ana.ProfilePictureUrl);
            Received.InOrder(() =>
            {
                _users.UpdateAsync(_ana);
                _files.Delete("/uploads/old.png");
            });
        }

        [Fact]
        public async Task A_file_that_isnt_an_image_is_refused_even_if_named_jpg()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => UploadPicture(Encoding.UTF8.GetBytes("<?php echo 'hi'; ?>")));

            Assert.Equal("Please upload a JPG, PNG or WEBP image", ex.Message);
            await _files.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<string>());
        }

        [Fact]
        public async Task An_empty_or_too_big_file_is_refused()
        {
            Assert.Equal("File is required",
                (await Assert.ThrowsAsync<BadRequestException>(() => UploadPicture(PngBytes, length: 0))).Message);
            Assert.Equal("The image must be 5 MB or smaller",
                (await Assert.ThrowsAsync<BadRequestException>(() => UploadPicture(PngBytes, length: 5 * 1024 * 1024 + 1))).Message);
        }

        [Fact]
        public async Task If_saving_to_the_database_fails_the_new_file_is_removed_and_the_old_kept()
        {
            _ana.ProfilePictureUrl = "/uploads/old.png";
            _files.SaveAsync(Arg.Any<Stream>(), ".png").Returns("/uploads/new.png");
            _users.UpdateAsync(_ana).Returns(Task.FromException(new Exception("database down")));

            await Assert.ThrowsAsync<Exception>(() => UploadPicture(PngBytes));

            _files.Received(1).Delete("/uploads/new.png");
            _files.DidNotReceive().Delete("/uploads/old.png");
        }

        [Fact]
        public async Task A_closed_account_cant_change_its_picture()
        {
            _ana.IsDeleted = true;

            await Assert.ThrowsAsync<NotFoundException>(() => UploadPicture(PngBytes));
        }

        // ================================================================== deleting my account

        [Fact]
        public async Task Deleting_my_account_with_the_right_password_closes_it()
        {
            _accountClosure.CloseAccountAsync(_ana).Returns("/uploads/ana.png");

            var oldPicture = await _service.DeleteMyAccountAsync(_ana.Id, AnaPassword);

            Assert.Equal("/uploads/ana.png", oldPicture);
            await _accountClosure.Received(1).CloseAccountAsync(_ana);
        }

        [Theory]
        [InlineData("wrong-password")]
        [InlineData("")]
        public async Task Deleting_my_account_needs_the_right_password(string password)
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.DeleteMyAccountAsync(_ana.Id, password));

            Assert.Equal("Password is incorrect", ex.Message);
            await _accountClosure.DidNotReceive().CloseAccountAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task An_admin_cant_delete_their_account_this_way()
        {
            // admins are removed by another admin (Admins page), never by themselves
            _ana.Role = UserRole.Admin;

            await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteMyAccountAsync(_ana.Id, AnaPassword));
            await _accountClosure.DidNotReceive().CloseAccountAsync(Arg.Any<User>());
        }

        // ================================================================== logout

        [Fact]
        public async Task Logging_out_revokes_the_refresh_token()
        {
            var stored = new RefreshToken { Id = Guid.NewGuid(), UserId = _ana.Id };
            _refreshTokens.GetByHashAsync(Sha256("my-refresh-token")).Returns(stored);

            await _service.LogoutAsync("my-refresh-token");

            await _refreshTokens.Received(1).TryRevokeAsync(stored.Id);
        }

        [Theory]
        [InlineData("")]
        [InlineData("unknown-token")]
        public async Task Logging_out_with_a_missing_or_unknown_token_does_nothing(string token)
        {
            await _service.LogoutAsync(token);   // no exception

            await _refreshTokens.DidNotReceive().TryRevokeAsync(Arg.Any<Guid>());
        }

        // ================================================================== profiles

        [Fact]
        public async Task A_profile_shows_ratings_completed_rides_and_age()
        {
            _ana.DateOfBirth = new DateTime(1995, 5, 20, 0, 0, 0, DateTimeKind.Utc);   // birthday already passed this year
            _ana.Gender = Gender.Female;
            _ratingService.GetAverageForUserAsync(_ana.Id).Returns(4.5);
            _ratingService.GetForUserAsync(_ana.Id).Returns(new List<RideVasil.Services.DTOs.Ratings.RatingResponse> { new(), new() });
            _rides.CountCompletedDriverRidesAsync(_ana.Id).Returns(7);
            _requests.CountCompletedPassengerRidesAsync(_ana.Id).Returns(3);

            var profile = await _service.GetByIdAsync(_ana.Id);

            Assert.Equal(4.5, profile.AverageRating);
            Assert.Equal(2, profile.TotalRatings);
            Assert.Equal(7, profile.DriverCompletedRides);
            Assert.Equal(3, profile.PassengerCompletedRides);
            Assert.Equal("Female", profile.Gender);
            Assert.Equal(31, profile.Age);
        }

        // today is 11 Nov 2026 (fake clock)
        [Theory]
        [InlineData(1995, 5, 20, 31)]     // birthday already passed this year
        [InlineData(1995, 11, 11, 31)]    // birthday today: the new age counts
        [InlineData(1995, 11, 12, 30)]    // birthday tomorrow: still 30
        [InlineData(1995, 12, 20, 30)]    // birthday later this year
        public async Task The_age_counts_full_years(int year, int month, int day, int expectedAge)
        {
            _ana.DateOfBirth = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);
            // a mock returns null for a List unless told otherwise; the profile counts the reviews
            _ratingService.GetForUserAsync(_ana.Id).Returns(new List<RideVasil.Services.DTOs.Ratings.RatingResponse>());

            Assert.Equal(expectedAge, (await _service.GetByIdAsync(_ana.Id)).Age);
        }

        [Fact]
        public async Task Profiles_of_unknown_users_say_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(Guid.NewGuid()));
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByEmailAsync("nobody@example.com"));
        }

        [Fact]
        public async Task A_user_can_be_found_by_email()
        {
            var user = await _service.GetByEmailAsync("ana@example.com");

            Assert.Equal(_ana.Id, user.Id);
            Assert.Equal("Petrova", user.LastName);
        }
    }
}
