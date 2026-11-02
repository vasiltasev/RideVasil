using RideVasil.Services.DTOs.Messages;

namespace RideVasil.Services.Interfaces
{
    // Pushes live updates to connected users. Implemented in the Web project with SignalR,
    // so the services don't depend on SignalR themselves.
    public interface IRealtimeNotifier
    {
        // a new chat message, sent to the ride's driver and accepted passengers
        Task MessageCreatedAsync(IEnumerable<Guid> userIds, MessageResponse message);

        // a chat message was deleted (by the admin): remove it from the open chats
        Task MessageDeletedAsync(IEnumerable<Guid> userIds, Guid rideId, Guid messageId);

        // "your notifications changed" -> the bell reloads its unread count
        Task NotificationsChangedAsync(IEnumerable<Guid> userIds);
    }
}
