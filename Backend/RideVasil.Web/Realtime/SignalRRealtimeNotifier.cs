using Microsoft.AspNetCore.SignalR;
using RideVasil.Services.DTOs.Messages;
using RideVasil.Services.Interfaces;
using RideVasil.Web.Hubs;

namespace RideVasil.Web.Realtime
{
    public class SignalRRealtimeNotifier : IRealtimeNotifier
    {
        private readonly IHubContext<RideHub> _hub;

        public SignalRRealtimeNotifier(IHubContext<RideHub> hub)
        {
            _hub = hub;
        }

        public Task MessageCreatedAsync(IEnumerable<Guid> userIds, MessageResponse message)
        {
            return _hub.Clients.Users(ToUserIds(userIds)).SendAsync("MessageCreated", message);
        }

        public Task MessageDeletedAsync(IEnumerable<Guid> userIds, Guid rideId, Guid messageId)
        {
            return _hub.Clients.Users(ToUserIds(userIds)).SendAsync("MessageDeleted", new { rideId, messageId });
        }

        public Task NotificationsChangedAsync(IEnumerable<Guid> userIds)
        {
            return _hub.Clients.Users(ToUserIds(userIds)).SendAsync("NotificationsChanged");
        }

        // SignalR identifies users by the JWT's NameIdentifier claim (the user's Guid as text)
        private static List<string> ToUserIds(IEnumerable<Guid> userIds)
        {
            return userIds.Distinct().Select(id => id.ToString()).ToList();
        }
    }
}
