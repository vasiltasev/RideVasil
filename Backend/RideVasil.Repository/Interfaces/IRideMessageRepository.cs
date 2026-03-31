using RideVasil.Domain.Models;

public interface IRideMessageRepository
{
    Task<List<RideMessage>> GetRideMessagesAsync(Guid rideId);

    Task AddAsync(RideMessage message);
}