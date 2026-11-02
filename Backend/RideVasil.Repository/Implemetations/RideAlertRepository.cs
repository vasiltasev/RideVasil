using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class RideAlertRepository : IRideAlertRepository
    {
        private readonly AppDbContext _context;

        public RideAlertRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(RideAlert alert)
        {
            _context.RideAlerts.Add(alert);
            await _context.SaveChangesAsync();
        }

        public async Task<List<RideAlert>> GetForUserAsync(Guid userId, DateOnly today)
        {
            // alerts for a day that has passed can never fire again
            await _context.RideAlerts
                .Where(a => a.UserId == userId && a.Date != null && a.Date < today)
                .ExecuteDeleteAsync();

            return await _context.RideAlerts
                .AsNoTracking()
                .Include(a => a.FromCity)
                .Include(a => a.ToCity)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        public async Task<int> CountActiveAsync(Guid userId, DateOnly today)
        {
            return await _context.RideAlerts.CountAsync(a => a.UserId == userId && (a.Date == null || a.Date >= today));
        }

        public async Task<bool> ExistsAsync(Guid userId, int fromCityId, int toCityId, DateOnly? date)
        {
            return await _context.RideAlerts.AnyAsync(a =>
                a.UserId == userId && a.FromCityId == fromCityId && a.ToCityId == toCityId && a.Date == date);
        }

        public async Task<bool> DeleteAsync(Guid alertId, Guid userId)
        {
            return await _context.RideAlerts
                .Where(a => a.Id == alertId && a.UserId == userId)
                .ExecuteDeleteAsync() == 1;
        }

        public async Task<List<Guid>> GetMatchingUserIdsAsync(int fromCityId, int toCityId, DateOnly localDate, Guid driverId)
        {
            return await _context.RideAlerts
                .Where(a =>
                    a.FromCityId == fromCityId &&
                    a.ToCityId == toCityId &&
                    (a.Date == null || a.Date == localDate) &&
                    a.UserId != driverId &&
                    !a.User.IsSuspended &&
                    !a.User.IsDeleted &&
                    !_context.UserBlocks.Any(b =>
                        (b.BlockerId == a.UserId && b.BlockedId == driverId) ||
                        (b.BlockerId == driverId && b.BlockedId == a.UserId)))
                .Select(a => a.UserId)
                .Distinct()
                .ToListAsync();
        }
    }
}
