using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Tests.Fakes;

namespace RideVasil.Tests.Services
{
    // Unit tests for AccountEmailService: "Confirm your email" and "Forgot password" links.
    //
    // Test doubles used here:
    //   - FakeEmailTokenRepository: a working in-memory repository for the links (a FAKE)
    //   - FakeEmailSender: keeps the emails instead of sending them, so we can read the link
    //   - FakeTimeProvider: a clock the test controls, e.g. clock.Advance(TimeSpan.FromHours(25))
    //   - NSubstitute mocks for the user and refresh-token repositories and the configuration
    public class AccountEmailServiceTests
    {
        private const string InvalidLink = "This link is invalid or has expired. Please ask for a new one.";

        // the fake clock starts at a fixed moment, so all times in the tests are exact
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly FakeEmailTokenRepository _tokens;
        private readonly FakeEmailSender _emails = new();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
        private readonly AccountEmailService _service;
        private readonly User _ana;

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public AccountEmailServiceTests()
        {
            _tokens = new FakeEmailTokenRepository(_clock);

            // the configuration only needs the website address used in the links
            var configuration = Substitute.For<IConfiguration>();
            configuration["App:FrontendUrl"].Returns("http://localhost:5173");

            _service = new AccountEmailService(_users, _tokens, _refreshTokens, _emails, configuration,
                NullLogger<AccountEmailService>.Instance, _clock);

            _ana = new User { Id = Guid.NewGuid(), Name = "Ana", Email = "ana@example.com", Role = UserRole.User };
            _users.GetByIdAsync(_ana.Id).Returns(_ana);
            _users.GetByEmailAsync("ana@example.com").Returns(_ana);
        }

        private static string Sha256(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private async Task<string> RegisterAndGetConfirmationToken()
        {
            await _service.SendConfirmationToNewUserAsync(_ana);
            return _emails.Sent.Last().Token;
        }

        private async Task<string> RequestResetAndGetToken()
        {
            var before = _emails.Sent.Count;
            await _service.RequestPasswordResetAsync("ana@example.com");
            return (await _emails.WaitForAsync(before + 1)).Last().Token;
        }

        // ================================================================== confirming the email

        [Fact]
        public async Task A_new_user_gets_a_confirmation_email_and_only_the_hash_is_stored()
        {
            await _service.SendConfirmationToNewUserAsync(_ana);

            var email = Assert.Single(_emails.Sent);
            Assert.Equal("ana@example.com", email.To);
            Assert.Equal("Confirm your email for Ride Fixer", email.Subject);
            Assert.Contains("http://localhost:5173/confirm-email?token=", email.Text);

            var stored = Assert.Single(_tokens.Tokens);
            Assert.Equal(EmailTokenPurpose.ConfirmEmail, stored.Purpose);
            // the database never sees the link itself, only its SHA-256 hash
            Assert.NotEqual(email.Token, stored.TokenHash);
            Assert.Equal(Sha256(email.Token), stored.TokenHash);
            Assert.Equal(Now.AddHours(24), stored.ExpiresAt);
        }

        [Fact]
        public async Task The_link_from_the_email_confirms_the_address()
        {
            var token = await RegisterAndGetConfirmationToken();

            await _service.ConfirmEmailAsync(token);

            Assert.True(_ana.EmailConfirmed);
            Assert.Equal(Now, _ana.EmailConfirmedAt);
            await _users.Received(1).UpdateAsync(_ana);
        }

        [Fact]
        public async Task A_confirmation_link_works_only_once()
        {
            var token = await RegisterAndGetConfirmationToken();
            await _service.ConfirmEmailAsync(token);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ConfirmEmailAsync(token));
            Assert.Equal(InvalidLink, ex.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("ABC123")]
        [InlineData("0000000000000000000000000000000000000000000000000000000000000000")]
        public async Task A_made_up_link_is_refused(string token)
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ConfirmEmailAsync(token));
            Assert.Equal(InvalidLink, ex.Message);
        }

        [Fact]
        public async Task A_confirmation_link_still_works_just_before_24_hours()
        {
            var token = await RegisterAndGetConfirmationToken();
            _clock.Advance(TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1));

            await _service.ConfirmEmailAsync(token);

            Assert.True(_ana.EmailConfirmed);
        }

        [Fact]
        public async Task A_confirmation_link_expires_after_24_hours()
        {
            var token = await RegisterAndGetConfirmationToken();
            _clock.Advance(TimeSpan.FromHours(24) + TimeSpan.FromMinutes(1));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ConfirmEmailAsync(token));

            Assert.Equal(InvalidLink, ex.Message);
            Assert.False(_ana.EmailConfirmed);
        }

        [Fact]
        public async Task A_password_reset_link_cant_be_used_to_confirm_the_email()
        {
            var resetToken = await RequestResetAndGetToken();

            await Assert.ThrowsAsync<BadRequestException>(() => _service.ConfirmEmailAsync(resetToken));
            Assert.False(_ana.EmailConfirmed);
        }

        // ================================================================== "Resend email"

        [Fact]
        public async Task Resending_gives_a_new_link_and_the_old_one_stops_working()
        {
            var oldToken = await RegisterAndGetConfirmationToken();
            _clock.Advance(TimeSpan.FromMinutes(2));

            var message = await _service.ResendConfirmationAsync(_ana.Id);
            var newToken = _emails.Sent.Last().Token;

            Assert.Equal("We sent a new confirmation link to ana@example.com.", message);
            await Assert.ThrowsAsync<BadRequestException>(() => _service.ConfirmEmailAsync(oldToken));
            await _service.ConfirmEmailAsync(newToken);
            Assert.True(_ana.EmailConfirmed);
        }

        [Fact]
        public async Task Resending_right_away_asks_to_wait_a_minute()
        {
            await RegisterAndGetConfirmationToken();
            _clock.Advance(TimeSpan.FromSeconds(30));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ResendConfirmationAsync(_ana.Id));

            Assert.Equal("We just sent you an email. Please wait a minute before asking for another one.", ex.Message);
            Assert.Single(_emails.Sent);
        }

        [Fact]
        public async Task At_most_5_confirmation_emails_an_hour()
        {
            await RegisterAndGetConfirmationToken();                 // email 1
            for (var i = 0; i < 4; i++)                              // emails 2-5, two minutes apart
            {
                _clock.Advance(TimeSpan.FromMinutes(2));
                await _service.ResendConfirmationAsync(_ana.Id);
            }
            _clock.Advance(TimeSpan.FromMinutes(2));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ResendConfirmationAsync(_ana.Id));
            Assert.Equal("You asked for too many emails. Please try again in an hour.", ex.Message);

            // an hour later it is allowed again
            _clock.Advance(TimeSpan.FromHours(1));
            await _service.ResendConfirmationAsync(_ana.Id);
            Assert.Equal(6, _emails.Sent.Count);
        }

        [Fact]
        public async Task Resending_after_confirming_says_it_is_already_confirmed()
        {
            _ana.EmailConfirmed = true;

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ResendConfirmationAsync(_ana.Id));
            Assert.Equal("Your email is already confirmed", ex.Message);
        }

        // ================================================================== forgot password

        [Fact]
        public async Task Forgot_password_sends_a_reset_link_that_expires_in_1_hour()
        {
            await _service.RequestPasswordResetAsync("  ANA@example.com ");

            var email = Assert.Single(await _emails.WaitForAsync(1));
            Assert.Equal("Reset your Ride Fixer password", email.Subject);
            Assert.Contains("http://localhost:5173/reset-password?token=", email.Text);
            Assert.Equal(Now.AddHours(1), Assert.Single(_tokens.Tokens).ExpiresAt);
        }

        [Fact]
        public async Task Forgot_password_for_an_unknown_email_sends_nothing()
        {
            // it must look exactly like a success (no exception), but nothing happens
            await _service.RequestPasswordResetAsync("nobody@example.com");

            await Task.Delay(200);   // give a (wrong) background email the chance to appear
            Assert.Empty(_emails.Sent);
            Assert.Empty(_tokens.Tokens);
        }

        [Theory]
        [InlineData(true, false)]    // suspended
        [InlineData(false, true)]    // deleted
        public async Task Suspended_or_deleted_accounts_get_no_reset_email(bool suspended, bool deleted)
        {
            _ana.IsSuspended = suspended;
            _ana.IsDeleted = deleted;

            await _service.RequestPasswordResetAsync("ana@example.com");

            await Task.Delay(200);
            Assert.Empty(_emails.Sent);
        }

        [Fact]
        public async Task Forgot_password_refuses_a_badly_written_email()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RequestPasswordResetAsync("not-an-email"));
            Assert.Equal("Please enter a valid email address", ex.Message);
        }

        [Fact]
        public async Task A_second_reset_request_within_a_minute_sends_nothing_new()
        {
            await RequestResetAndGetToken();
            _clock.Advance(TimeSpan.FromSeconds(20));

            await _service.RequestPasswordResetAsync("ana@example.com");   // no error, just nothing

            await Task.Delay(200);
            Assert.Single(_emails.Sent);
        }

        // ================================================================== resetting the password

        [Fact]
        public async Task The_reset_link_sets_a_new_hashed_password_and_logs_out_other_devices()
        {
            var token = await RequestResetAndGetToken();

            await _service.ResetPasswordAsync(token, "Brand-new9");

            Assert.True(BCrypt.Net.BCrypt.Verify("Brand-new9", _ana.PasswordHash));
            Assert.NotEqual("Brand-new9", _ana.PasswordHash);                    // never stored as plain text
            Assert.True(_ana.EmailConfirmed);                                    // they opened a link sent to this inbox
            await _users.Received(1).UpdateAsync(_ana);
            await _refreshTokens.Received(1).RevokeAllForUserAsync(_ana.Id);
        }

        [Fact]
        public async Task A_reset_link_works_only_once()
        {
            var token = await RequestResetAndGetToken();
            await _service.ResetPasswordAsync(token, "Brand-new9");

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ResetPasswordAsync(token, "Another-1x"));
            Assert.Equal(InvalidLink, ex.Message);
        }

        [Fact]
        public async Task A_weak_new_password_is_refused_and_the_link_can_still_be_used()
        {
            var token = await RequestResetAndGetToken();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ResetPasswordAsync(token, "short"));
            Assert.Equal("New password must be 8-100 characters and include a letter and a number", ex.Message);

            await _service.ResetPasswordAsync(token, "Brand-new9");   // the same link still works
            Assert.True(BCrypt.Net.BCrypt.Verify("Brand-new9", _ana.PasswordHash));
        }

        [Fact]
        public async Task A_reset_link_expires_after_1_hour()
        {
            var token = await RequestResetAndGetToken();
            _clock.Advance(TimeSpan.FromMinutes(61));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.ResetPasswordAsync(token, "Brand-new9"));

            Assert.Equal(InvalidLink, ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        // ================================================================== a message from an admin

        [Fact]
        public async Task An_admin_message_is_emailed_with_a_link_into_the_app()
        {
            await _service.SendAdminMessageAsync(_ana, "Please be on time.", "/help-safety");

            var email = Assert.Single(await _emails.WaitForAsync(1));
            Assert.Equal("ana@example.com", email.To);
            Assert.Equal("A message from Ride Fixer", email.Subject);
            Assert.Contains("Please be on time.", email.Text);
            Assert.Contains("http://localhost:5173/help-safety", email.Text);
        }

        [Fact]
        public async Task An_admin_message_without_a_link_opens_the_home_page()
        {
            await _service.SendAdminMessageAsync(_ana, "Hello", null);

            var email = Assert.Single(await _emails.WaitForAsync(1));
            Assert.Contains("Open Ride Fixer: http://localhost:5173/", email.Text);
        }
    }
}
