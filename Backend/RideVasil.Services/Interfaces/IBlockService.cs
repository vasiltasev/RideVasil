using RideVasil.Services.DTOs.Users;

namespace RideVasil.Services.Interfaces
{
    public interface IBlockService
    {
        Task<List<BlockedUserResponse>> GetMyBlocksAsync(Guid userId);

        Task BlockAsync(Guid userId, Guid blockedUserId);

        Task UnblockAsync(Guid userId, Guid blockedUserId);
    }
}
