using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class WaitlistRepository : IWaitlistRepository
    {
        private readonly AppDbContext _context;

        public WaitlistRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task JoinAsync(Guid rideId, Guid userId)
        {
            // one statement, so a double click can't add someone twice or fail
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO ""WaitlistEntries"" (""RideId"", ""UserId"", ""CreatedAt"")
                VALUES ({rideId}, {userId}, {DateTime.UtcNow})
                ON CONFLICT (""RideId"", ""UserId"") DO NOTHING");
        }

        public async Task<bool> LeaveAsync(Guid rideId, Guid userId)
        {
            return await _context.WaitlistEntries
                .Where(w => w.RideId == rideId && w.UserId == userId)
                .ExecuteDeleteAsync() == 1;
        }

        public async Task<int?> GetPositionAsync(Guid rideId, Guid userId)
        {
            var positions = await GetPositionsAsync(userId, new[] { rideId });
            return positions.TryGetValue(rideId, out var position) ? position : null;
        }

        public async Task<Dictionary<Guid, int>> GetPositionsAsync(Guid userId, IEnumerable<Guid> rideIds)
        {
            var ids = rideIds.Distinct().ToList();

            var rows = await _context.WaitlistEntries
                .Where(w => w.UserId == userId && ids.Contains(w.RideId))
                .Select(w => new
                {
                    w.RideId,
                    // people who joined earlier
                    Ahead = _context.WaitlistEntries.Count(o => o.RideId == w.RideId && o.CreatedAt < w.CreatedAt)
                })
                .ToListAsync();

            return rows.ToDictionary(r => r.RideId, r => r.Ahead + 1);
        }

        public async Task<Dictionary<Guid, int>> GetCountsAsync(IEnumerable<Guid> rideIds)
        {
            var ids = rideIds.Distinct().ToList();

            return await _context.WaitlistEntries
                .Where(w => ids.Contains(w.RideId))
                .GroupBy(w => w.RideId)
                .Select(g => new { RideId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RideId, x => x.Count);
        }

        public async Task<List<Guid>> GetUserIdsAsync(Guid rideId)
        {
            return await _context.WaitlistEntries
                .Where(w => w.RideId == rideId)
                .OrderBy(w => w.CreatedAt).ThenBy(w => w.UserId)
                .Select(w => w.UserId)
                .ToListAsync();
        }

        public async Task<List<WaitlistRow>> GetForUserAsync(Guid userId)
        {
            var now = DateTime.UtcNow;

            var entries = await _context.WaitlistEntries
                .AsNoTracking()
                .Include(w => w.Ride).ThenInclude(r => r.FromCity)
                .Include(w => w.Ride).ThenInclude(r => r.ToCity)
                .Include(w => w.Ride).ThenInclude(r => r.Driver)
                .Where(w => w.UserId == userId && w.Ride.Status == RideStatus.Active && w.Ride.DepartureTime > now)
                .OrderBy(w => w.Ride.DepartureTime)
                .ToListAsync();

            var rideIds = entries.Select(e => e.RideId).ToList();
            var positions = await GetPositionsAsync(userId, rideIds);
            var counts = await GetCountsAsync(rideIds);

            return entries.Select(e => new WaitlistRow
            {
                Entry = e,
                Ride = e.Ride,
                Position = positions.TryGetValue(e.RideId, out var p) ? p : 0,
                WaitingCount = counts.TryGetValue(e.RideId, out var c) ? c : 0
            }).ToList();
        }
    }
}
