namespace RideVasil.Services.DTOs.Users;

public class UserResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string? ProfilePictureUrl { get; set; }

    public double AverageRating { get; set; }

    public int TotalRatings { get; set; }

    public string Gender { get; set; } = string.Empty;

    public int Age { get; set; }

    public int DriverCompletedRides { get; set; }

    public int PassengerCompletedRides { get; set; }

    // account closed by an admin (shown as "Deleted user")
    public bool IsDeleted { get; set; }

    // false until the user clicks the link in the "Confirm your email" message
    public bool EmailConfirmed { get; set; }

}
