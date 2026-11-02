namespace RideVasil.Domain.Models
{
    // A saved search: "tell me when someone publishes a ride from FromCity to ToCity (on Date)".
    // Date is a local (North Macedonian) calendar day; null = any date.
    public class RideAlert
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public int FromCityId { get; set; }

        public int ToCityId { get; set; }

        public DateOnly? Date { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;

        public City FromCity { get; set; } = null!;

        public City ToCity { get; set; } = null!;
    }
}
