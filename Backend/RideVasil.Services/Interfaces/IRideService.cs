using RideVasil.Services.DTOs.Rides;

namespace RideVasil.Services.Interfaces;

public interface IRideService
{
    Task<RideResponse> GetByIdAsync(Guid rideId, Guid userId);
    Task<Guid> CreateAsync(CreateRideRequest request, Guid driverId);

    Task UpdateDriverRideAsync(Guid rideId, Guid userId, DriverUpdateRideRequest request);

    Task<List<RideResponse>> SearchAsync(RideSearchRequest request, Guid userId);

    Task ActivateAsync(Guid rideId, Guid userId);

    Task CompleteAsync(Guid rideId, Guid userId);

    Task CancelAsync(Guid rideId, Guid userId);

    Task UpdateSeatsAsync(Guid rideId, int newSeats, Guid userId);

    Task<List<RideResponse>> GetByDriverAsync(Guid driverId);

    Task<List<PastRideResponse>> GetPastRidesAsync(Guid userId);

    Task<RideParticipantsResponse> GetRideParticipantsAsync(Guid rideId, Guid userId);

    Task<List<RideResponse>> GetUpcomingPassengerRidesAsync(Guid userId);

    Task<RideParticipantsResponse> GetRideParticipantsToRateAsync(Guid rideId, Guid userId);

    Task<List<RideResponse>> GetCompletedRidesForUserAsync(Guid userId);
}