namespace RideVasil.Services.DTOs.Users;

// Body of POST api/users/refresh and api/users/logout
public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
