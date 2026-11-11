using RideVasil.Domain.Enums;

namespace RideVasil.Services.DTOs.Users;

public class UserRegisterRequest
{
    public string Name { get; set; } = null!;

    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string Phone { get; set; } = null!;

    public Gender Gender { get; set; }

    public DateTime DateOfBirth { get; set; }
}
