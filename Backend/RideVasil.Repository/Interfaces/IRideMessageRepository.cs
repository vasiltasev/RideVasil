using RideVasil.Domain.Models;

public interface IRideMessageRepository
{
    Task<List<RideMessage>> GetRideMessagesAsync(Guid rideId);

    Task AddAsync(RideMessage message);

    // unread message counts for the chats the user can currently see (only rides with at least one unread)
    Task<List<(Guid RideId, bool AsDriver, int Count)>> GetUnreadCountsAsync(Guid userId);

    // remember that the user has read the ride's chat up to now
    Task MarkReadAsync(Guid userId, Guid rideId, DateTime readAt);
}