namespace RideVasil.Domain.Models
{
    // When a user last looked at a ride's group chat; messages after this time count as unread.
    // One row per (user, ride), created the first time the user reads that chat.
    public class RideChatRead
    {
        public Guid UserId { get; set; }

        public Guid RideId { get; set; }

        public DateTime LastReadAt { get; set; }

        public User User { get; set; } = null!;

        public Ride Ride { get; set; } = null!;
    }
}
