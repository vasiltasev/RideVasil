using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    // Everything one refresh of the demo writes (built by DemoDataBuilder in the services project)
    public class DemoData
    {
        public List<User> Users { get; } = new();
        public List<SavedCar> Cars { get; } = new();
        public List<Ride> Rides { get; } = new();
        public List<RideRequest> Requests { get; } = new();
        public List<RideMessage> Messages { get; } = new();
        public List<RideChatRead> ChatReads { get; } = new();
        public List<Rating> Ratings { get; } = new();
        public List<Notification> Notifications { get; } = new();
    }

    public record WaitingRequest(Guid RequestId, Guid DriverId);

    public interface IDemoRepository
    {
        // when the demo data was last built: the newest ride of the drivers nobody can log in as
        Task<DateTime?> GetLastRefreshAsync(IReadOnlyCollection<Guid> hostIds);

        // Removes everything the demo people have and writes the new data, in one transaction.
        // False if another copy of the app already refreshed it after "freshSince".
        Task<bool> ReplaceAsync(DemoData data, IReadOnlyCollection<Guid> hostIds, DateTime freshSince);

        // pending requests, made before the given time, on active rides of these drivers with a free seat
        Task<List<WaitingRequest>> GetWaitingRequestsAsync(IReadOnlyCollection<Guid> hostIds, DateTime requestedBefore);
    }
}
