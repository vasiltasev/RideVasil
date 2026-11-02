using RideVasil.Services.DTOs.Users;

namespace RideVasil.Services.Interfaces
{
    public interface ISavedCarService
    {
        Task<List<SavedCarResponse>> GetMineAsync(Guid userId);

        Task<SavedCarResponse> CreateAsync(Guid userId, SavedCarRequest request);

        Task<SavedCarResponse> UpdateAsync(Guid userId, Guid carId, SavedCarRequest request);

        Task DeleteAsync(Guid userId, Guid carId);

        Task SetDefaultAsync(Guid userId, Guid carId);
    }
}
