using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface ISavedCarRepository
    {
        // default car first, then newest
        Task<List<SavedCar>> GetForUserAsync(Guid userId);

        // tracked, so changes can be saved with UpdateAsync; null if it isn't this user's car
        Task<SavedCar?> GetAsync(Guid carId, Guid userId);

        Task AddAsync(SavedCar car);

        Task UpdateAsync(SavedCar car);

        Task<bool> DeleteAsync(Guid carId, Guid userId);

        // makes this car the user's only default (one transaction)
        Task SetDefaultAsync(Guid carId, Guid userId);
    }
}
