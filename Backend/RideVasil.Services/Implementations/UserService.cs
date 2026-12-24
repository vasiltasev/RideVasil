using Microsoft.EntityFrameworkCore;
using BCrypt.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Demo;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RideVasil.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;
        private readonly IRatingService _ratingService;
        private readonly IRideRepository _rideRepository;
        private readonly IRideRequestRepository _rideRequestRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IAccountClosureService _accountClosureService;
        private readonly IAccountEmailService _accountEmailService;
        private readonly IFileStorage _fileStorage;
        private readonly TimeProvider _time;

        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        // how long a refresh token stays valid (Jwt:RefreshTokenDays in appsettings, default 30)
        private int RefreshTokenDays =>
            int.TryParse(_configuration["Jwt:RefreshTokenDays"], out var days) && days > 0 ? days : 30;


        public UserService(
    IUserRepository userRepository,
    IConfiguration configuration,
    IRatingService ratingService,
    IRideRepository rideRepository,
    IRideRequestRepository rideRequestRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IAccountClosureService accountClosureService,
    IAccountEmailService accountEmailService,
    IFileStorage fileStorage,
    TimeProvider time)
        {
            _time = time;
            _fileStorage = fileStorage;
            _accountEmailService = accountEmailService;
            _accountClosureService = accountClosureService;
            _refreshTokenRepository = refreshTokenRepository;
            _userRepository = userRepository;
            _configuration = configuration;
            _ratingService = ratingService;
            _rideRepository = rideRepository;
            _rideRequestRepository = rideRequestRepository;
        }


        private string GenerateJwtToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.Role, user.Role.ToString())
    };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: UtcNow.AddMinutes(
                    int.Parse(_configuration["Jwt:ExpireMinutes"]!)),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task RegisterAsync(UserRegisterRequest request)
        {
            var name = InputRules.Name(request.Name, "First name");
            var lastName = InputRules.Name(request.LastName, "Last name");
            var email = InputRules.Email(request.Email);
            InputRules.Password(request.Password);
            var phone = InputRules.Phone(request.Phone);
            var dateOfBirth = InputRules.DateOfBirth(request.DateOfBirth);

            if (!Enum.IsDefined(request.Gender))
                throw new BadRequestException("Please choose a gender");

            var existingUser = await _userRepository.GetByEmailAsync(email);

            if (existingUser != null)
                throw new BadRequestException("User already exists");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = name,
                LastName = lastName,
                Email = email,
                Phone = phone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Gender = request.Gender,
                DateOfBirth = dateOfBirth,
            };

            try
            {
                await _userRepository.AddAsync(user);
            }
            catch (DbUpdateException)
            {
                // two sign-ups with the same email at the same moment: the unique index
                // (IX_Users_Email_Lower) blocks the second one
                if (await _userRepository.GetByEmailAsync(email) != null)
                    throw new BadRequestException("User already exists");

                throw;
            }

            // "Confirm your email" (a failed email is logged; the user can press "Resend email")
            await _accountEmailService.SendConfirmationToNewUserAsync(user);
        }


        // Login function
        public async Task<LoginResponse?> LoginAsync(UserLoginRequest request)
        {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password) ||
            request.Email.Length > InputRules.EmailMax || request.Password.Length > InputRules.PasswordMax)
            return null;

        var user = await _userRepository.GetByEmailAsync(request.Email);

        // closed accounts can't log in (their email and password were replaced anyway)
        if (user == null || user.IsDeleted)
            return null;

        var validPassword = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

        if (!validPassword)
            return null;

        // only after the right password, so this doesn't reveal which emails exist
        if (user.IsSuspended && user.SuspendedUntil != null && user.SuspendedUntil <= UtcNow)
        {
            // the temporary suspension is over; the background job may not have run yet
            user.IsSuspended = false;
            user.SuspendedAt = null;
            user.SuspendedUntil = null;
            await _userRepository.UpdateAsync(user);
        }

        if (user.IsSuspended)
            throw new ForbiddenException(user.SuspendedUntil == null
                ? "This account has been suspended. Please contact Ride Fixer support."
                : $"This account is suspended until {LocalTime.FromUtc(user.SuspendedUntil.Value).ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture)}. Please contact Ride Fixer support if you have questions.");

        await _refreshTokenRepository.DeleteOldForUserAsync(user.Id);

        return await IssueTokensAsync(user);
       }

        public async Task<LoginResponse?> LoginToDemoAsync(Guid userId)
        {
            // no password is checked here, so never for any other account
            if (!DemoPeople.IsShared(userId))
                throw new ForbiddenException("Not a demo account");

            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || user.IsDeleted || user.IsSuspended)
                return null;

            await _refreshTokenRepository.DeleteOldForUserAsync(user.Id);

            return await IssueTokensAsync(user);
        }

        public async Task<LoginResponse?> RefreshAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return null;

            var stored = await _refreshTokenRepository.GetByHashAsync(HashToken(refreshToken));

            if (stored == null || stored.RevokedAt != null || stored.ExpiresAt <= UtcNow)
                return null;

            // each refresh token works once; if two requests race, only one gets new tokens
            if (!await _refreshTokenRepository.TryRevokeAsync(stored.Id))
                return null;

            var user = await _userRepository.GetByIdAsync(stored.UserId);

            if (user == null || user.IsDeleted || user.IsSuspended)
                return null;

            return await IssueTokensAsync(user);
        }

        public async Task LogoutAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return;

            var stored = await _refreshTokenRepository.GetByHashAsync(HashToken(refreshToken));

            if (stored != null)
                await _refreshTokenRepository.TryRevokeAsync(stored.Id);
        }

        // a short-lived JWT plus a new random refresh token (only its hash is saved)
        private async Task<LoginResponse> IssueTokensAsync(User user)
        {
            var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(64));

            await _refreshTokenRepository.AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TokenHash = HashToken(refreshToken),
                CreatedAt = UtcNow,
                ExpiresAt = UtcNow.AddDays(RefreshTokenDays)
            });

            return new LoginResponse
            {
                Token = GenerateJwtToken(user),
                RefreshToken = refreshToken,
                Role = user.Role.ToString()
            };
        }

        public async Task<string> EnsureAdminAccountAsync(string email, string password)
        {
            email = email.Trim();

            if (password.Length < 8)
                return "Admin account not created: Admin:Password must be at least 8 characters";

            var existing = await _userRepository.GetByEmailAsync(email);

            if (existing != null)
            {
                // never turn somebody's normal account into the admin
                return existing.Role == UserRole.Admin
                    ? $"Admin account {email} is ready"
                    : $"Admin account not created: {email} already belongs to a regular user";
            }

            // Admin:Email only creates the FIRST admin (or a new one if every admin was removed).
            // Further admins are added on the Admins page, so a removed admin doesn't come back on restart.
            if (await _userRepository.CountActiveAdminsAsync() > 0)
                return $"Admin:Email {email} skipped: admin accounts already exist (add more on the Admins page)";

            await _userRepository.AddAsync(new User
            {
                Id = Guid.NewGuid(),
                Name = "Ride Fixer",
                LastName = "Admin",
                Email = email,
                Phone = "",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = UserRole.Admin,
                EmailConfirmed = true,
                EmailConfirmedAt = UtcNow,
                DateOfBirth = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                CreatedAt = UtcNow
            });

            return $"Admin account {email} created";
        }

        public async Task<string?> DeleteMyAccountAsync(Guid userId, string password)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || user.IsDeleted || user.Role != UserRole.User)
                throw new NotFoundException("User not found");

            if (string.IsNullOrEmpty(password) || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                throw new BadRequestException("Password is incorrect");

            // logs them out everywhere too: their refresh tokens are deleted and the
            // per-request account check rejects their login token
            return await _accountClosureService.CloseAccountAsync(user);
        }

        private static string HashToken(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }


        public async Task<UserResponse> GetByEmailAsync(string email)
        {
            var user = await _userRepository.GetByEmailAsync(email);

            if (user == null)
                throw new NotFoundException("User not found");

            return new UserResponse
            {
                Id = user.Id,
                Name = user.Name,
                LastName = user.LastName,
                Email = user.Email,
                Phone = user.Phone
            };
        }

        public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
                throw new NotFoundException("User not found");

            if (string.IsNullOrEmpty(request.CurrentPassword) || !BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                throw new BadRequestException("Current password is incorrect");

            InputRules.Password(request.NewPassword, "New password");

            if (request.NewPassword == request.CurrentPassword)
                throw new BadRequestException("The new password must be different from the current one");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            await _userRepository.UpdateAsync(user);

            // sign out every other device; the current one keeps working until its token expires
            await _refreshTokenRepository.RevokeAllForUserAsync(userId);
        }

        public async Task<UserResponse> GetByIdAsync(Guid id)
        {
            var user = await _userRepository.GetByIdAsync(id);

            if (user == null)
                throw new NotFoundException("User not found");

            var averageRating = await _ratingService.GetAverageForUserAsync(id);

            var totalRatings = (await _ratingService.GetForUserAsync(id)).Count;

            var driverCompleted = await _rideRepository.CountCompletedDriverRidesAsync(id);

            var passengerCompleted = await _rideRequestRepository.CountCompletedPassengerRidesAsync(id);

            // full years: one less if this year's birthday (in local time) hasn't come yet
            var today = LocalTime.FromUtc(UtcNow).Date;
            var age = today.Year - user.DateOfBirth.Year;
            if (user.DateOfBirth.Date > today.AddYears(-age))
                age--;

            return new UserResponse
            {
                Id = user.Id,
                Name = user.Name,
                LastName = user.LastName,
                Email = user.Email,
                Phone = user.Phone,
                ProfilePictureUrl = user.ProfilePictureUrl,
                AverageRating = averageRating,
                TotalRatings = totalRatings,
                Gender = user.Gender.ToString(),
                Age = age,
                DriverCompletedRides = driverCompleted,
                PassengerCompletedRides = passengerCompleted,
                IsDeleted = user.IsDeleted,
                EmailConfirmed = user.EmailConfirmed,


            };
        }

        public async Task<string> ChangeProfilePictureAsync(Guid userId, Stream content, long length)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || user.IsDeleted)
                throw new NotFoundException("User not found");

            // every visitor would see the picture
            if (DemoPeople.IsShared(userId))
                throw new ForbiddenException("The demo accounts can't change their photo. Create your own account to try this.");

            if (length <= 0)
                throw new BadRequestException("File is required");

            if (length > ImageFiles.MaxBytes)
                throw new BadRequestException("The image must be 5 MB or smaller");

            // the type comes from the file's bytes, not its name
            if (!content.CanSeek)
            {
                var copy = new MemoryStream();
                await content.CopyToAsync(copy);
                copy.Position = 0;
                content = copy;
            }

            var extension = ImageFiles.DetectExtension(content)
                ?? throw new BadRequestException("Please upload a JPG, PNG or WEBP image");

            var oldUrl = user.ProfilePictureUrl;
            var newUrl = await _fileStorage.SaveAsync(content, extension);

            try
            {
                user.ProfilePictureUrl = newUrl;
                await _userRepository.UpdateAsync(user);
            }
            catch
            {
                // nothing points to the new file, so don't leave it lying around
                _fileStorage.Delete(newUrl);
                throw;
            }

            // only after the database points to the new picture
            _fileStorage.Delete(oldUrl);

            return newUrl;
        }


    }
}
