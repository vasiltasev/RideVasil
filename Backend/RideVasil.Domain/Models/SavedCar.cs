namespace RideVasil.Domain.Models
{
    // A car the user saved in Profile -> My cars, to pick when creating or editing a ride.
    // Only the owner sees it. A ride keeps its own copy of the car details, so editing or
    // deleting a saved car never changes rides that were already posted.
    public class SavedCar
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public string Make { get; set; } = string.Empty;

        public string Model { get; set; } = string.Empty;

        public int Year { get; set; }

        public string Color { get; set; } = string.Empty;

        public string LicensePlate { get; set; } = string.Empty;

        // the car Create ride starts with (at most one per user)
        public bool IsDefault { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
    }
}
