namespace RideVasil.Services.DTOs.Users;

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; }

    public string NewPassword { get; set; }
}