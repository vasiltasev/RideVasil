namespace RideVasil.Domain.Models
{
    // "Blocker doesn't want to ride with Blocked". Works both ways: neither sees the other's rides
    // in search, can request a seat on them, or can be accepted into a ride with the other.
    // The blocked person is never told.
    public class UserBlock
    {
        public Guid BlockerId { get; set; }

        public Guid BlockedId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User Blocker { get; set; } = null!;

        public User Blocked { get; set; } = null!;
    }
}
