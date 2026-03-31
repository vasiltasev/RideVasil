using RideVasil.Services.DTOs.Users;

namespace RideVasil.Services.Interfaces;

public interface IUserService
{
    Task RegisterAsync(UserRegisterRequest request);
    Task<LoginResponse?> LoginAsync(UserLoginRequest request);
    Task<UserResponse> GetByIdAsync(Guid id);
    Task<UserResponse> GetByEmailAsync(string email);

    Task UpdateProfilePictureAsync(Guid userId, string profilePictureUrl);

    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);


}
