using RideVasil.Services.DTOs.Users;

namespace RideVasil.Services.Interfaces;

public interface IUserService
{
    Task RegisterAsync(UserRegisterRequest request);
    Task<LoginResponse?> LoginAsync(UserLoginRequest request);

    // new token pair for a valid refresh token (which is used up); null if it is invalid/expired/used
    Task<LoginResponse?> RefreshAsync(string refreshToken);

    Task LogoutAsync(string refreshToken);

    // creates the admin account at startup if it doesn't exist; returns a line for the log
    Task<string> EnsureAdminAccountAsync(string email, string password);

    // closes the user's own account after checking the password; returns the old photo URL
    Task<string?> DeleteMyAccountAsync(Guid userId, string password);
    Task<UserResponse> GetByIdAsync(Guid id);
    Task<UserResponse> GetByEmailAsync(string email);

    // checks the image, saves it, and deletes the previous picture; returns the new URL
    Task<string> ChangeProfilePictureAsync(Guid userId, Stream content, long length);

    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);


}
