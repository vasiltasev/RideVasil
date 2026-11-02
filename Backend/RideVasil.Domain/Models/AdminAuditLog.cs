namespace RideVasil.Domain.Models
{
    // One line per admin action (suspend user, delete ride, ...), shown on the admin "Audit log" page
    public class AdminAuditLog
    {
        public Guid Id { get; set; }

        // the admin who did it
        public Guid AdminId { get; set; }

        // e.g. "SuspendUser", "DeleteRide" (see AdminActions in the services project)
        public string Action { get; set; } = string.Empty;

        // "User", "Ride", "Message", "Rating" or "AllUsers"
        public string TargetType { get; set; } = string.Empty;

        public Guid? TargetId { get; set; }

        // readable description, e.g. "Ana Petrova (ana@example.com) - reason: spam"
        public string Details { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User Admin { get; set; } = null!;
    }
}
