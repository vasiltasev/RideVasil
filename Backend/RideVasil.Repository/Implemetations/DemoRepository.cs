using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class DemoRepository : IDemoRepository
    {
        // any fixed number: the PostgreSQL lock that lets only one refresh run at a time
        private const long RefreshLock = 7261_2026;

        private readonly AppDbContext _context;

        public DemoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<DateTime?> GetLastRefreshAsync(IReadOnlyCollection<Guid> hostIds)
        {
            return await _context.Rides
                .Where(r => hostIds.Contains(r.DriverId))
                .MaxAsync(r => (DateTime?)r.CreatedAt);
        }

        public async Task<bool> ReplaceAsync(DemoData data, IReadOnlyCollection<Guid> hostIds, DateTime freshSince)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // during a deployment two copies of the app can start together: the second waits here,
            // then sees that the work is done. The lock ends with the transaction.
            await _context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({RefreshLock})");

            if (await GetLastRefreshAsync(hostIds) >= freshSince)
                return false;

            await RemoveOldAsync(data.Users.Select(u => u.Id).ToList());

            // the people keep their row (and id), so links to their profiles and logins keep working
            foreach (var user in data.Users)
            {
                var existing = await _context.Users.FirstOrDefaultAsync(u => u.Id == user.Id);

                if (existing == null)
                    _context.Users.Add(user);
                else
                    _context.Entry(existing).CurrentValues.SetValues(user);
            }

            _context.SavedCars.AddRange(data.Cars);
            _context.Rides.AddRange(data.Rides);
            _context.RideRequests.AddRange(data.Requests);
            _context.RideMessages.AddRange(data.Messages);
            _context.RideChatReads.AddRange(data.ChatReads);
            _context.Ratings.AddRange(data.Ratings);
            _context.Notifications.AddRange(data.Notifications);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }

        private async Task RemoveOldAsync(List<Guid> userIds)
        {
            // seats the demo people took on real users' upcoming rides go back to those rides
            await _context.Rides
                .Where(r => r.Status == RideStatus.Active && !userIds.Contains(r.DriverId) &&
                    r.RideRequests.Any(q => userIds.Contains(q.PassengerId) && q.Status == RideRequestStatus.Accepted))
                .ExecuteUpdateAsync(s => s.SetProperty(
                    r => r.AvailableSeats,
                    r => r.AvailableSeats + r.RideRequests.Count(q => userIds.Contains(q.PassengerId) && q.Status == RideRequestStatus.Accepted)));

            // notifications have no foreign key to the ride, so they don't disappear with it
            await _context.Notifications
                .Where(n => userIds.Contains(n.UserId) ||
                    _context.Rides.Any(r => r.Id == n.RideId && userIds.Contains(r.DriverId)))
                .ExecuteDeleteAsync();

            // what the demo people did on real users' rides
            await _context.RideRequests.Where(r => userIds.Contains(r.PassengerId)).ExecuteDeleteAsync();
            await _context.RideMessages.Where(m => userIds.Contains(m.SenderId)).ExecuteDeleteAsync();
            await _context.RideChatReads.Where(c => userIds.Contains(c.UserId)).ExecuteDeleteAsync();
            await _context.Ratings.Where(r => userIds.Contains(r.FromUserId) || userIds.Contains(r.ToUserId)).ExecuteDeleteAsync();
            await _context.WaitlistEntries.Where(w => userIds.Contains(w.UserId)).ExecuteDeleteAsync();

            // their own settings
            await _context.SavedCars.Where(c => userIds.Contains(c.UserId)).ExecuteDeleteAsync();
            await _context.RideAlerts.Where(a => userIds.Contains(a.UserId)).ExecuteDeleteAsync();
            await _context.UserBlocks.Where(b => userIds.Contains(b.BlockerId) || userIds.Contains(b.BlockedId)).ExecuteDeleteAsync();
            await _context.UserReports.Where(r => userIds.Contains(r.ReporterId) || userIds.Contains(r.ReportedUserId)).ExecuteDeleteAsync();

            // their rides, with the requests, chats, ratings and waiting lists on them (cascade)
            await _context.Rides.Where(r => userIds.Contains(r.DriverId)).ExecuteDeleteAsync();
        }

        public async Task<List<WaitingRequest>> GetWaitingRequestsAsync(IReadOnlyCollection<Guid> hostIds, DateTime requestedBefore)
        {
            return await _context.RideRequests
                .Where(r => r.Status == RideRequestStatus.Pending && r.CreatedAt <= requestedBefore &&
                    hostIds.Contains(r.Ride.DriverId) && r.Ride.Status == RideStatus.Active && r.Ride.AvailableSeats > 0)
                .OrderBy(r => r.CreatedAt)
                .Select(r => new WaitingRequest(r.Id, r.Ride.DriverId))
                .ToListAsync();
        }
    }
}
