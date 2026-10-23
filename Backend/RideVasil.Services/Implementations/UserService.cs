using BCrypt.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implementations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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


        public UserService(
    IUserRepository userRepository,
    IConfiguration configuration,
    IRatingService ratingService,
    IRideRepository rideRepository,
    IRideRequestRepository rideRequestRepository)
        {
            _userRepository = userRepository;
            _configuration = configuration;
            _ratingService = ratingService;
            _rideRepository = rideRepository;
            _rideRequestRepository = rideRequestRepository;
        }


        private string GenerateJwtToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email)
    };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(
                    int.Parse(_configuration["Jwt:ExpireMinutes"])),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task RegisterAsync(UserRegisterRequest request)
        {
            var existingUser = await _userRepository.GetByEmailAsync(request.Email);

            if (existingUser != null)
                throw new BadRequestException("User already exists");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                LastName = request.LastName,
                Email = request.Email,
                Phone = request.Phone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Gender = request.Gender,
                DateOfBirth = DateTime.SpecifyKind(request.DateOfBirth, DateTimeKind.Utc),
            };

            await _userRepository.AddAsync(user);
        }


        // Login function
        public async Task<LoginResponse?> LoginAsync(UserLoginRequest request)
        {
        var user = await _userRepository.GetByEmailAsync(request.Email);

        if (user == null)
            return null;

        var validPassword = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

        if (!validPassword)
            return null;

        var token = GenerateJwtToken(user);

        return new LoginResponse
        {
            Token = token
        };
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

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                throw new BadRequestException("Current password is incorrect");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            await _userRepository.UpdateAsync(user);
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

            var age = DateTime.UtcNow.Year - user.DateOfBirth.Year;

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


            };
        }

        public async Task UpdateProfilePictureAsync(Guid userId, string url)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
                throw new NotFoundException("User not found");

            user.ProfilePictureUrl = url;

            await _userRepository.UpdateAsync(user);
        }


    }
}
