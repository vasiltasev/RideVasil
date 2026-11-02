using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface IUserBlockRepository
    {
        // does nothing if the block already exists
        Task AddAsync(Guid blockerId, Guid blockedId);

        // false if there was no such block
        Task<bool> RemoveAsync(Guid blockerId, Guid blockedId);

        // the people this user blocked, newest first
        Task<List<UserBlock>> GetBlockedByAsync(Guid blockerId);

        // true if userId blocked any of the others, or any of them blocked userId
        Task<bool> AnyBlockBetweenAsync(Guid userId, IEnumerable<Guid> others);
    }
}
