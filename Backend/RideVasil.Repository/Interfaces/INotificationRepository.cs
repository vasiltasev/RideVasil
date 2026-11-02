using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface INotificationRepository
    {
        Task AddRangeAsync(IEnumerable<Notification> notifications);

        Task<List<Notification>> GetForUserAsync(Guid userId, int take);

        Task<int> CountUnreadAsync(Guid userId);

        // returns false when the notification doesn't exist or belongs to someone else
        Task<bool> MarkReadAsync(Guid notificationId, Guid userId);

        Task MarkAllReadAsync(Guid userId);

        // users who already have a notification of this type for this ride
        Task<List<Guid>> GetNotifiedUserIdsAsync(Guid rideId, string type);
    }
}
