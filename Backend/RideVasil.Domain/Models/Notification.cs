namespace RideVasil.Domain.Models
{
    // An in-app notification shown under the bell in the top bar
    public class Notification
    {
        public Guid Id { get; set; }

        // the user the notification is for
        public Guid UserId { get; set; }

        // what happened, e.g. "RequestReceived" (see NotificationTypes in the services project)
        public string Type { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        // frontend page to open when the notification is clicked, e.g. "/my-rides"
        public string? Link { get; set; }

        public Guid? RideId { get; set; }

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
    }
}
