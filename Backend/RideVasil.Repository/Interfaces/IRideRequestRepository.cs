using System;
using System.Collections.Generic;
using System.Text;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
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


    }
}
