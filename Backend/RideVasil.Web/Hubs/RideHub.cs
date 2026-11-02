using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace RideVasil.Web.Hubs
{
    // Live channel at /hubs/ride. Clients only listen; messages are still sent through the
    // REST API, and the server pushes to specific users (identified by the JWT's NameIdentifier).
    //
    // Events sent to clients:
    //   "MessageCreated"        (MessageResponse) - a new message in one of the user's rides
    //   "MessageDeleted"        ({ rideId, messageId }) - a message was deleted by the admin
    //   "NotificationsChanged"  ()                - the user's notifications changed
    [Authorize]
    public class RideHub : Hub
    {
    }
}
