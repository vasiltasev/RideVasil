namespace RideVasil.Services.DTOs.Users;

public class LoginResponse
{
    public string Token { get; set; } = default!;

    // used to get a new Token when it expires (POST api/users/refresh)
    public string RefreshToken { get; set; } = default!;

    // "User" or "Admin": the frontend opens the admin area for admins
    public string Role { get; set; } = default!;
}
