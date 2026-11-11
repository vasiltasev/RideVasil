using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Email;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class AccountEmailService : IAccountEmailService
    {
        private static readonly TimeSpan ConfirmLinkLifetime = TimeSpan.FromHours(24);
        private static readonly TimeSpan ResetLinkLifetime = TimeSpan.FromHours(1);

        // resend limits per account and kind of email
        private static readonly TimeSpan MinTimeBetweenEmails = TimeSpan.FromMinutes(1);
        private const int MaxEmailsPerHour = 5;

        private const string InvalidLink = "This link is invalid or has expired. Please ask for a new one.";

        private readonly IUserRepository _userRepository;
        private readonly IEmailTokenRepository _tokenRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AccountEmailService> _logger;
        private readonly TimeProvider _time;

        public AccountEmailService(
            IUserRepository userRepository,
            IEmailTokenRepository tokenRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IEmailSender emailSender,
            IConfiguration configuration,
            ILogger<AccountEmailService> logger,
            TimeProvider time)
        {
            _time = time;
            _userRepository = userRepository;
            _tokenRepository = tokenRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _emailSender = emailSender;
            _configuration = configuration;
            _logger = logger;
        }

        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        // the website the links open, e.g. http://localhost:5173 (App:FrontendUrl)
        private string FrontendUrl => (_configuration["App:FrontendUrl"] ?? "").TrimEnd('/');

        public async Task SendConfirmationToNewUserAsync(User user)
        {
            try
            {
                await CreateAndSendAsync(user, EmailTokenPurpose.ConfirmEmail);
            }
            catch (Exception ex)
            {
                // the account exists anyway; the user can press "Resend email" later
                _logger.LogError(ex, "Could not send the confirmation email to user {UserId}", user.Id);
            }
        }

        public async Task<string> ResendConfirmationAsync(Guid userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || user.IsDeleted)
                throw new NotFoundException("User not found");

            if (user.EmailConfirmed)
                throw new BadRequestException("Your email is already confirmed");

            await EnsureNotTooManyAsync(user.Id, EmailTokenPurpose.ConfirmEmail, throwIfTooMany: true);

            try
            {
                await CreateAndSendAsync(user, EmailTokenPurpose.ConfirmEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not resend the confirmation email to user {UserId}", user.Id);
                throw new BadRequestException("We couldn't send the email right now. Please try again in a few minutes.");
            }

            return $"We sent a new confirmation link to {user.Email}.";
        }

        public async Task ConfirmEmailAsync(string token)
        {
            var stored = await GetUsableTokenAsync(token, EmailTokenPurpose.ConfirmEmail);
            var user = await _userRepository.GetByIdAsync(stored.UserId);

            if (user == null || user.IsDeleted)
                throw new BadRequestException(InvalidLink);

            // two clicks at the same moment: only one uses the link (the second sees "invalid")
            if (!await _tokenRepository.TryUseAsync(stored.Id))
                throw new BadRequestException(InvalidLink);

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                user.EmailConfirmedAt = UtcNow;
                await _userRepository.UpdateAsync(user);
            }
        }

        public async Task RequestPasswordResetAsync(string email)
        {
            // a badly written email can be refused; it says nothing about which accounts exist
            var normalized = InputRules.Email(email);
            var user = await _userRepository.GetByEmailAsync(normalized);

            // no account, a closed or suspended one, or too many emails lately: do nothing,
            // but answer exactly like a success so the page never reveals who is registered
            if (user == null || user.IsDeleted || user.IsSuspended)
                return;

            if (!await EnsureNotTooManyAsync(user.Id, EmailTokenPurpose.ResetPassword, throwIfTooMany: false))
                return;

            var link = await CreateTokenAsync(user, EmailTokenPurpose.ResetPassword);
            var content = EmailTemplates.ResetPassword(user.Name, link);
            var sender = _emailSender;
            var logger = _logger;

            // Sent in the background: waiting for Brevo would make the answer slower only when the
            // account exists, and that difference would reveal registered emails. The sender doesn't
            // use the database, so it's safe to run after this request has finished.
            _ = Task.Run(async () =>
            {
                try
                {
                    await sender.SendAsync(user.Email, user.Name, content.Subject, content.Html, content.Text);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Could not send the password reset email to user {UserId}", user.Id);
                }
            });
        }

        public async Task ResetPasswordAsync(string token, string newPassword)
        {
            InputRules.Password(newPassword, "New password");

            var stored = await GetUsableTokenAsync(token, EmailTokenPurpose.ResetPassword);
            var user = await _userRepository.GetByIdAsync(stored.UserId);

            if (user == null || user.IsDeleted)
                throw new BadRequestException(InvalidLink);

            if (!await _tokenRepository.TryUseAsync(stored.Id))
                throw new BadRequestException(InvalidLink);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);

            // they opened a link sent to this inbox, so the address is confirmed too
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                user.EmailConfirmedAt = UtcNow;
            }

            await _userRepository.UpdateAsync(user);

            // log out every device (someone else may have known the old password) and
            // cancel any other reset links still waiting in the inbox
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id);
            await _tokenRepository.InvalidateAllForUserAsync(user.Id, EmailTokenPurpose.ResetPassword);
        }

        public Task SendAdminMessageAsync(User user, string message, string? link)
        {
            var content = EmailTemplates.AdminMessage(user.Name, message, FrontendUrl + (link ?? "/"));
            var sender = _emailSender;
            var logger = _logger;

            _ = Task.Run(async () =>
            {
                try
                {
                    await sender.SendAsync(user.Email, user.Name, content.Subject, content.Html, content.Text);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Could not email the admin message to user {UserId}", user.Id);
                }
            });

            return Task.CompletedTask;
        }

        // ---------------------------------------------------------------------

        private async Task CreateAndSendAsync(User user, EmailTokenPurpose purpose)
        {
            var link = await CreateTokenAsync(user, purpose);

            var content = purpose == EmailTokenPurpose.ConfirmEmail
                ? EmailTemplates.ConfirmEmail(user.Name, link)
                : EmailTemplates.ResetPassword(user.Name, link);

            await _emailSender.SendAsync(user.Email, user.Name, content.Subject, content.Html, content.Text);
        }

        // saves a new link (only its hash) and returns the full URL to put in the email
        private async Task<string> CreateTokenAsync(User user, EmailTokenPurpose purpose)
        {
            await _tokenRepository.DeleteOldForUserAsync(user.Id);

            // only the newest link of each kind works
            await _tokenRepository.InvalidateAllForUserAsync(user.Id, purpose);

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var lifetime = purpose == EmailTokenPurpose.ConfirmEmail ? ConfirmLinkLifetime : ResetLinkLifetime;

            await _tokenRepository.AddAsync(new EmailToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Purpose = purpose,
                TokenHash = HashToken(token),
                CreatedAt = UtcNow,
                ExpiresAt = UtcNow.Add(lifetime)
            });

            var page = purpose == EmailTokenPurpose.ConfirmEmail ? "confirm-email" : "reset-password";
            return $"{FrontendUrl}/{page}?token={token}";
        }

        private async Task<EmailToken> GetUsableTokenAsync(string token, EmailTokenPurpose purpose)
        {
            // our tokens are 64 hex characters; anything else can't be one
            if (string.IsNullOrWhiteSpace(token) || token.Length > 128)
                throw new BadRequestException(InvalidLink);

            var stored = await _tokenRepository.GetByHashAsync(HashToken(token.Trim()), purpose);

            if (stored == null || stored.UsedAt != null || stored.ExpiresAt <= UtcNow)
                throw new BadRequestException(InvalidLink);

            return stored;
        }

        // true when another email may be sent; otherwise throws (resend button) or returns false (forgot password)
        private async Task<bool> EnsureNotTooManyAsync(Guid userId, EmailTokenPurpose purpose, bool throwIfTooMany)
        {
            var last = await _tokenRepository.GetLastCreatedAtAsync(userId, purpose);
            var tooSoon = last != null && last.Value > UtcNow - MinTimeBetweenEmails;
            var tooMany = !tooSoon &&
                await _tokenRepository.CountSinceAsync(userId, purpose, UtcNow.AddHours(-1)) >= MaxEmailsPerHour;

            if (!tooSoon && !tooMany)
                return true;

            if (!throwIfTooMany)
                return false;

            throw new BadRequestException(tooSoon
                ? "We just sent you an email. Please wait a minute before asking for another one."
                : "You asked for too many emails. Please try again in an hour.");
        }

        private static string HashToken(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }
    }
}
