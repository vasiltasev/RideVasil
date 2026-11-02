using RideVasil.Domain.Enums;

namespace RideVasil.Domain.Models
{
    // A user reporting another user to the admin (from the reported user's profile page).
    // The reported user is never told who reported them.
    public class UserReport
    {
        public Guid Id { get; set; }

        public Guid ReporterId { get; set; }

        public Guid ReportedUserId { get; set; }

        public ReportReason Reason { get; set; }

        // required when Reason is Other
        public string? Comment { get; set; }

        public ReportStatus Status { get; set; } = ReportStatus.Open;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // filled in when the admin resolves or dismisses the report
        public DateTime? ReviewedAt { get; set; }

        public Guid? ReviewedByAdminId { get; set; }

        // the admin's private note (not shown to either user)
        public string? AdminNote { get; set; }

        public User Reporter { get; set; } = null!;

        public User ReportedUser { get; set; } = null!;

        public User? ReviewedByAdmin { get; set; }
    }
}
