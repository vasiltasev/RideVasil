using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace RideVasil.Repositories.Interfaces
{
    public interface IRideRepository
    {
        Task<Ride?> GetByIdAsync(Guid id);
        Task<List<Ride>> SearchAsync(int fromCityId, int toCityId, DateTime? departureDate, RideStatus? status, int? driverGender, string? sortBy,
        string? sortOrder,
        int page,
        int pageSize);
        Task AddAsync(Ride ride);
        Task UpdateAsync(Ride ride);

        Task<List<Ride>> GetByDriverIdAsync(Guid driverId);

        Task<List<Ride>> GetUpcomingForPassengerAsync(Guid passengerId);

        Task<int> CountCompletedDriverRidesAsync(Guid driverId);

        Task<List<Ride>> GetCompletedRidesForUserAsync(Guid userId);


    }
}
