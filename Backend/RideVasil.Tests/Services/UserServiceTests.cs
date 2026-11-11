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
                Substitute.For<IRatingService>(),
                Substitute.For<IRideRepository>(),
                Substitute.For<IRideRequestRepository>(),
                _refreshTokens,
                Substitute.For<IAccountClosureService>(),
                _accountEmails,
                Substitute.For<IFileStorage>(),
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
    }
}
