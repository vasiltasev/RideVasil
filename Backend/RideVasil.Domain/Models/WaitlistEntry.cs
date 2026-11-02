namespace RideVasil.Domain.Models
{
    // Someone waiting for a seat on a full ride. Their place in line is the order of CreatedAt.
    // When a seat frees up, everyone waiting is notified; the first to request the seat gets it.
    // The entry is removed when they request a seat on the ride or leave the list.
    public class WaitlistEntry
    {
        public Guid RideId { get; set; }

        public Guid UserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Ride Ride { get; set; } = null!;

        public User User { get; set; } = null!;
    }
}
