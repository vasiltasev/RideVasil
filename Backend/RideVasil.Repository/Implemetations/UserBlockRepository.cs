using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class UserBlockRepository : IUserBlockRepository
    {
        private readonly AppDbContext _context;

        public UserBlockRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Guid blockerId, Guid blockedId)
        {
            // one statement, so a double click can't create two rows or fail
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO ""UserBlocks"" (""BlockerId"", ""BlockedId"", ""CreatedAt"")
                VALUES ({blockerId}, {blockedId}, {DateTime.UtcNow})
                ON CONFLICT (""BlockerId"", ""BlockedId"") DO NOTHING");
        }

        public async Task<bool> RemoveAsync(Guid blockerId, Guid blockedId)
        {
            return await _context.UserBlocks
                .Where(b => b.BlockerId == blockerId && b.BlockedId == blockedId)
                .ExecuteDeleteAsync() == 1;
        }

        public async Task<List<UserBlock>> GetBlockedByAsync(Guid blockerId)
        {
            return await _context.UserBlocks
                .AsNoTracking()
                .Include(b => b.Blocked)
                .Where(b => b.BlockerId == blockerId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> AnyBlockBetweenAsync(Guid userId, IEnumerable<Guid> others)
        {
            var ids = others.Where(id => id != userId).Distinct().ToList();
            if (ids.Count == 0) return false;

            return await _context.UserBlocks.AnyAsync(b =>
                (b.BlockerId == userId && ids.Contains(b.BlockedId)) ||
                (b.BlockedId == userId && ids.Contains(b.BlockerId)));
        }
    }
}
