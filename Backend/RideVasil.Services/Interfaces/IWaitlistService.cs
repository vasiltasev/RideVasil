using RideVasil.Domain.Models;
using RideVasil.Services.DTOs.Rides;

namespace RideVasil.Services.Interfaces
{
    public interface IWaitlistService
    {
        Task<WaitlistJoinResponse> JoinAsync(Guid userId, Guid rideId);

        Task LeaveAsync(Guid userId, Guid rideId);

        Task<List<WaitlistItemResponse>> GetMineAsync(Guid userId);

        // a seat may have freed up: if the ride has a free seat, tell everyone waiting. Never throws.
        Task NotifySeatFreedAsync(Guid rideId);

        // the ride was cancelled (or deleted): tell everyone waiting. Never throws.
        // rideDeleted: the notification gets no ride id, because the ride and its notifications are removed
        Task NotifyRideCancelledAsync(Ride ride, bool rideDeleted = false);
    }
}
