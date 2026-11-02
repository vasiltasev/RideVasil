using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface IRideAlertRepository
    {
        Task AddAsync(RideAlert alert);

        // the user's alerts that haven't expired, newest first (expired ones are removed first)
        Task<List<RideAlert>> GetForUserAsync(Guid userId, DateOnly today);

        Task<int> CountActiveAsync(Guid userId, DateOnly today);

        Task<bool> ExistsAsync(Guid userId, int fromCityId, int toCityId, DateOnly? date);

        // false if it doesn't exist or belongs to someone else
        Task<bool> DeleteAsync(Guid alertId, Guid userId);

        // users with an alert for this route on this day (or any day), whose account is active and
        // who have no block with the driver; the driver is never included
        Task<List<Guid>> GetMatchingUserIdsAsync(int fromCityId, int toCityId, DateOnly localDate, Guid driverId);
    }
}
