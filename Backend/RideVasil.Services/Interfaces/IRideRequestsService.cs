using RideVasil.Domain.Models;

namespace RideVasil.Services.Interfaces
{
    public interface IRideRequestService
    {
        Task RequestSeatAsync(Guid rideId, Guid passengerId);

 
        Task AcceptAsync(Guid rideRequestId, Guid userId);
        Task RejectAsync(Guid rideRequestId, Guid userId);
        Task CancelByPassengerAsync(Guid rideRequestId, Guid userId);
        Task CancelByDriverAsync(Guid rideRequestId, Guid userId);
        Task<List<RideRequestResponse>> GetMyRequestsAsync(Guid passengerId);
        Task<List<RideRequestResponse>> GetDriverRequestsAsync(Guid driverId);
        Task<List<RideRequestResponse>> GetRequestsForRideAsync(Guid rideId, Guid userId);

        Task LeaveRideAsync(Guid rideId, Guid userId);

    }
}
