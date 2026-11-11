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
        Task<List<Ride>> SearchAsync(int fromCityId, int toCityId, DateTime? departureFromUtc, DateTime? departureToUtc, RideStatus? status, int? driverGender, string? sortBy,
        string? sortOrder,
        int? minSeats,
        decimal? maxPrice,
        double? minDriverRating,
        int page,
        int pageSize,
        Guid? viewerId = null);
        Task AddAsync(Ride ride);
        Task UpdateAsync(Ride ride);

        Task<List<Ride>> GetByDriverIdAsync(Guid driverId);

        Task<List<Ride>> GetUpcomingForPassengerAsync(Guid passengerId);

        Task<int> CountCompletedDriverRidesAsync(Guid driverId);

        Task<List<Ride>> GetCompletedRidesForUserAsync(Guid userId);

        // created or published rides that departed before the cutoff (for the auto-finish job)
        Task<List<Ride>> GetUnfinishedDepartedBeforeAsync(DateTime cutoff);

        // changes the status only if it is still "expected"; returns false if someone changed it meanwhile
        Task<bool> TryChangeStatusAsync(Guid rideId, RideStatus expected, RideStatus newStatus);

        // the driver edits the seat count (the only place seats are set directly)
        Task SetAvailableSeatsAsync(Guid rideId, int seats);

        // the seat count as it is in the database right now (seats change through direct updates,
        // so a ride loaded earlier in the same request can show an old number)
        Task<int?> GetCurrentSeatsAsync(Guid rideId);

        // published rides departing between the two times (for departure reminders)
        Task<List<Ride>> GetActiveDepartingBetweenAsync(DateTime from, DateTime to);


    }
}
