using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Notifications;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Interfaces;
using RideVasil.Services.Localization;

namespace RideVasil.Services.Implementations
{
    // Values stored in Notification.Type
    public static class NotificationTypes
    {
        public const string RequestReceived = "RequestReceived";
        public const string RequestAccepted = "RequestAccepted";
        public const string RequestDeclined = "RequestDeclined";
        public const string RequestCancelled = "RequestCancelled";
        public const string PassengerLeft = "PassengerLeft";
        public const string RemovedFromRide = "RemovedFromRide";
        public const string RideCancelled = "RideCancelled";
        public const string RideCompleted = "RideCompleted";
        public const string RideAutoCompleted = "RideAutoCompleted";
        public const string RideAutoCancelled = "RideAutoCancelled";
        public const string RideReminder = "RideReminder";
        public const string Announcement = "Announcement";
        public const string AdminMessage = "AdminMessage";
        public const string AccountReactivated = "AccountReactivated";
        public const string ReportReviewed = "ReportReviewed";
        public const string RideAlert = "RideAlert";
        public const string WaitlistSeatOpen = "WaitlistSeatOpen";
        public const string WaitlistRideCancelled = "WaitlistRideCancelled";
    }

    public class NotificationService : INotificationService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        // how many of the latest notifications the bell shows
        private const int ListSize = 30;

        private readonly INotificationRepository _notificationRepository;
        private readonly IRealtimeNotifier _realtimeNotifier;

        public NotificationService(INotificationRepository notificationRepository, IRealtimeNotifier realtimeNotifier,
            TimeProvider time)
        {
            _time = time;
            _notificationRepository = notificationRepository;
            _realtimeNotifier = realtimeNotifier;
        }

        public async Task<List<NotificationResponse>> GetMineAsync(Guid userId, string? language = null)
        {
            var notifications = await _notificationRepository.GetForUserAsync(userId, ListSize);

            return notifications.Select(n => new NotificationResponse
            {
                Id = n.Id,
                Type = n.Type,
                Message = Translator.Notification(n.Type, n.Message, language),
                Link = n.Link,
                RideId = n.RideId,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            }).ToList();
        }

        public async Task<int> GetUnreadCountAsync(Guid userId)
        {
            return await _notificationRepository.CountUnreadAsync(userId);
        }

        public async Task MarkReadAsync(Guid notificationId, Guid userId)
        {
            var found = await _notificationRepository.MarkReadAsync(notificationId, userId);

            if (!found)
                throw new NotFoundException("Notification not found");
        }

        public async Task MarkAllReadAsync(Guid userId)
        {
            await _notificationRepository.MarkAllReadAsync(userId);
        }

        public async Task NotifyAsync(IEnumerable<Guid> userIds, string type, string message, string? link, Guid? rideId)
        {
            try
            {
                var notifications = userIds
                    .Distinct()
                    .Select(userId => new Notification
                    {
                        Id = Guid.NewGuid(),
                        UserId = userId,
                        Type = type,
                        Message = message,
                        Link = link,
                        RideId = rideId,
                        IsRead = false,
                        CreatedAt = UtcNow
                    })
                    .ToList();

                if (notifications.Count == 0)
                    return;

                await _notificationRepository.AddRangeAsync(notifications);

                // tell connected users right away so the bell updates without waiting for its next check
                try
                {
                    await _realtimeNotifier.NotificationsChangedAsync(notifications.Select(n => n.UserId));
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Live notification push failed: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                // the triggering action already succeeded; don't fail it because of a notification
                Console.Error.WriteLine($"Notification ({type}) could not be saved: {ex.Message}");
            }
        }

        public async Task<int> NotifyOnceAsync(IEnumerable<Guid> userIds, string type, string message, string? link, Guid rideId)
        {
            try
            {
                var already = await _notificationRepository.GetNotifiedUserIdsAsync(rideId, type);
                var toNotify = userIds.Distinct().Except(already).ToList();

                if (toNotify.Count == 0)
                    return 0;

                await NotifyAsync(toNotify, type, message, link, rideId);
                return toNotify.Count;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Notification ({type}) could not be checked: {ex.Message}");
                return 0;
            }
        }

        // "Skopje → Ohrid", used in notification texts
        public static string Route(Ride ride)
        {
            return $"{ride.FromCity?.Name} → {ride.ToCity?.Name}";
        }
    }
}
