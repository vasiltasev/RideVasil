using RideVasil.Services.DTOs.Notifications;

namespace RideVasil.Services.Interfaces
{
    public interface INotificationService
    {
        Task<List<NotificationResponse>> GetMineAsync(Guid userId, string? language = null);

        Task<int> GetUnreadCountAsync(Guid userId);

        Task MarkReadAsync(Guid notificationId, Guid userId);

        Task MarkAllReadAsync(Guid userId);

        // Creates notifications for the given users. Never throws: a failed notification
        // must not make the action that triggered it (accept, cancel, ...) fail.
        Task NotifyAsync(IEnumerable<Guid> userIds, string type, string message, string? link, Guid? rideId);

        // Like NotifyAsync, but skips users who already got this type of notification for this ride.
        // Returns how many users were notified.
        Task<int> NotifyOnceAsync(IEnumerable<Guid> userIds, string type, string message, string? link, Guid rideId);
    }
}
