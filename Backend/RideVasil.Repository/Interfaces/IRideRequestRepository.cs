using System;
using System.Collections.Generic;
using System.Text;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public enum AcceptResult
    {
        Accepted,
        NotPending,
        NoSeats
    }

    public interface IRideRequestRepository
    {
        Task<RideRequest?> GetByIdAsync(Guid id);
        Task<RideRequest?> GetByRideAndPassengerAsync(Guid rideId, Guid passengerId);
        Task AddAsync(RideRequest rideRequest);
        Task UpdateAsync(RideRequest rideRequest);
        Task<bool> ExistsAcceptedRequestAsync(Guid rideId, Guid passengerId);
        Task<List<RideRequest>> GetByPassengerIdAsync(Guid passengerId);
        Task<List<RideRequest>> GetByRideIdAsync(Guid rideId);

        Task<int> CountAcceptedAsync(Guid rideId);

        Task<List<Guid>> GetAcceptedPassengerIds(Guid rideId);

        Task<int> CountCompletedPassengerRidesAsync(Guid userId);

        // Accepts a pending request and takes one seat, both or neither (one transaction).
        // Safe when two accepts happen at the same moment: only one can get the last seat.
        Task<AcceptResult> TryAcceptAsync(Guid rideRequestId, Guid rideId);

        // Sets the request to Rejected if it is still in the "expected" status, and gives the seat
        // back if it was accepted (one transaction). False if the request changed meanwhile.
        Task<bool> TryRejectAsync(Guid rideRequestId, Guid rideId, RideVasil.Domain.Enums.RideRequestStatus expected);


    }
}
