using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    // One of the user's waiting lists, with their place in line
    public class WaitlistRow
    {
        public WaitlistEntry Entry { get; set; } = null!;
        public Ride Ride { get; set; } = null!;
        public int Position { get; set; }
        public int WaitingCount { get; set; }
    }

    public interface IWaitlistRepository
    {
        // does nothing if they are already on the list
        Task JoinAsync(Guid rideId, Guid userId);

        // false if they weren't on the list
        Task<bool> LeaveAsync(Guid rideId, Guid userId);

        // 1 = first in line; null = not on the list
        Task<int?> GetPositionAsync(Guid rideId, Guid userId);

        // the user's place in line on each of these rides (only rides they wait for)
        Task<Dictionary<Guid, int>> GetPositionsAsync(Guid userId, IEnumerable<Guid> rideIds);

        // how many people wait on each of these rides (only rides with someone waiting)
        Task<Dictionary<Guid, int>> GetCountsAsync(IEnumerable<Guid> rideIds);

        // everyone waiting on the ride, first in line first
        Task<List<Guid>> GetUserIdsAsync(Guid rideId);

        // the user's waiting lists on published rides that haven't departed, soonest departure first
        Task<List<WaitlistRow>> GetForUserAsync(Guid userId);
    }
}
