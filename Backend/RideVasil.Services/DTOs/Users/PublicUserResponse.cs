namespace RideVasil.Services.DTOs.Users;

// What other members may see about a user (GET /api/users/{id}).
// Unlike UserResponse it has no Email or Phone; those are only returned by /api/users/me.
public class PublicUserResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? ProfilePictureUrl { get; set; }

    public double AverageRating { get; set; }

    public int TotalRatings { get; set; }

    public string Gender { get; set; } = string.Empty;

    public int Age { get; set; }

    public int DriverCompletedRides { get; set; }

    public int PassengerCompletedRides { get; set; }

    public bool IsDeleted { get; set; }

    public static PublicUserResponse From(UserResponse user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        LastName = user.LastName,
        ProfilePictureUrl = user.ProfilePictureUrl,
        AverageRating = user.AverageRating,
        TotalRatings = user.TotalRatings,
        Gender = user.Gender,
        Age = user.Age,
        DriverCompletedRides = user.DriverCompletedRides,
        PassengerCompletedRides = user.PassengerCompletedRides,
        IsDeleted = user.IsDeleted
    };
}
