using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class AdminRepository : IAdminRepository
    {
        private readonly AppDbContext _context;

        public AdminRepository(AppDbContext context)
        {
            _context = context;
        }

        // normal (non-admin) accounts
        private IQueryable<User> Members => _context.Users.Where(u => u.Role == UserRole.User);

        public async Task<AdminStats> GetStatsAsync()
        {
            var now = DateTime.UtcNow;
            var weekAgo = now.AddDays(-7);

            var ridesByStatus = await _context.Rides
                .GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            return new AdminStats
            {
                Users = await Members.CountAsync(u => !u.IsDeleted),
                NewUsersLast7Days = await Members.CountAsync(u => !u.IsDeleted && u.CreatedAt >= weekAgo),
                SuspendedUsers = await Members.CountAsync(u => u.IsSuspended && !u.IsDeleted),
                DeletedUsers = await Members.CountAsync(u => u.IsDeleted),
                RidesByStatus = ridesByStatus.ToDictionary(x => x.Status, x => x.Count),
                UpcomingRides = await _context.Rides.CountAsync(r => r.Status == RideStatus.Active && r.DepartureTime > now),
                PendingRequests = await _context.RideRequests.CountAsync(r => r.Status == RideRequestStatus.Pending),
                AcceptedRequests = await _context.RideRequests.CountAsync(r => r.Status == RideRequestStatus.Accepted),
                Messages = await _context.RideMessages.CountAsync(),
                MessagesLast7Days = await _context.RideMessages.CountAsync(m => m.CreatedAt >= weekAgo),
                Ratings = await _context.Ratings.CountAsync(),
                AverageRating = await _context.Ratings.AverageAsync(r => (double?)r.Score),
                OpenReports = await _context.UserReports.CountAsync(r => r.Status == ReportStatus.Open)
            };
        }

        private IQueryable<AdminUserRow> UserRows(IQueryable<User> users)
        {
            return users.Select(u => new AdminUserRow
            {
                User = u,
                RidesAsDriver = _context.Rides.Count(r => r.DriverId == u.Id),
                RidesAsPassenger = _context.RideRequests.Count(rr => rr.PassengerId == u.Id && rr.Status == RideRequestStatus.Accepted),
                AverageRating = _context.Ratings.Where(r => r.ToUserId == u.Id).Average(r => (double?)r.Score),
                RatingCount = _context.Ratings.Count(r => r.ToUserId == u.Id)
            });
        }

        public async Task<(List<AdminUserRow> Items, int Total)> SearchUsersAsync(string? search, string? status, int page, int pageSize)
        {
            var query = Members.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = $"%{search.Trim()}%";
                query = query.Where(u =>
                    EF.Functions.ILike(u.Name + " " + u.LastName, term) ||
                    EF.Functions.ILike(u.Email, term) ||
                    EF.Functions.ILike(u.Phone, term));
            }

            query = status switch
            {
                "active" => query.Where(u => !u.IsSuspended && !u.IsDeleted),
                "suspended" => query.Where(u => u.IsSuspended && !u.IsDeleted),
                "deleted" => query.Where(u => u.IsDeleted),
                _ => query
            };

            var total = await query.CountAsync();

            var items = await UserRows(query.OrderByDescending(u => u.CreatedAt))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<AdminUserRow?> GetUserRowAsync(Guid userId)
        {
            return await UserRows(_context.Users.AsNoTracking().Where(u => u.Id == userId)).FirstOrDefaultAsync();
        }

        public async Task<List<Ride>> GetRidesByDriverAsync(Guid userId)
        {
            return await _context.Rides
                .AsNoTracking()
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.RideRequests)
                .Where(r => r.DriverId == userId)
                .OrderByDescending(r => r.DepartureTime)
                .ToListAsync();
        }

        public async Task<List<RideRequest>> GetRequestsByPassengerAsync(Guid userId)
        {
            return await _context.RideRequests
                .AsNoTracking()
                .Include(rr => rr.Ride).ThenInclude(r => r.FromCity)
                .Include(rr => rr.Ride).ThenInclude(r => r.ToCity)
                .Include(rr => rr.Ride).ThenInclude(r => r.Driver)
                .Where(rr => rr.PassengerId == userId)
                .OrderByDescending(rr => rr.Ride.DepartureTime)
                .ToListAsync();
        }

        private IQueryable<AdminRatingRow> RatingRows(IQueryable<Rating> ratings)
        {
            return from r in ratings
                   join giver in _context.Users on r.FromUserId equals giver.Id
                   join receiver in _context.Users on r.ToUserId equals receiver.Id
                   join ride in _context.Rides on r.RideId equals ride.Id
                   select new AdminRatingRow
                   {
                       Rating = r,
                       FromUserName = giver.Name + " " + giver.LastName,
                       ToUserName = receiver.Name + " " + receiver.LastName,
                       FromCityName = ride.FromCity.Name,
                       ToCityName = ride.ToCity.Name
                   };
        }

        public async Task<List<AdminRatingRow>> GetRatingsForUserAsync(Guid userId, bool received)
        {
            var ratings = _context.Ratings.AsNoTracking()
                .Where(r => received ? r.ToUserId == userId : r.FromUserId == userId);

            return await RatingRows(ratings)
                .OrderByDescending(x => x.Rating.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Guid>> GetActiveUserIdsAsync()
        {
            return await Members
                .Where(u => !u.IsSuspended && !u.IsDeleted)
                .Select(u => u.Id)
                .ToListAsync();
        }

        public async Task<(List<AdminRideRow> Items, int Total)> SearchRidesAsync(string? search, RideStatus? status, int page, int pageSize)
        {
            var query = _context.Rides.AsNoTracking();

            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = $"%{search.Trim()}%";
                query = query.Where(r =>
                    EF.Functions.ILike(r.FromCity.Name, term) ||
                    EF.Functions.ILike(r.ToCity.Name, term) ||
                    EF.Functions.ILike(r.Driver.Name + " " + r.Driver.LastName, term) ||
                    EF.Functions.ILike(r.Driver.Email, term));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(r => r.DepartureTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new AdminRideRow
                {
                    Ride = r,
                    AcceptedCount = r.RideRequests.Count(rr => rr.Status == RideRequestStatus.Accepted),
                    PendingCount = r.RideRequests.Count(rr => rr.Status == RideRequestStatus.Pending),
                    MessageCount = r.Messages.Count()
                })
                .ToListAsync();

            // the projection above doesn't load navigation properties; fetch cities and drivers for this page
            var ids = items.Select(i => i.Ride.Id).ToList();
            var withNames = await _context.Rides
                .AsNoTracking()
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.Driver)
                .Where(r => ids.Contains(r.Id))
                .ToDictionaryAsync(r => r.Id);

            foreach (var item in items)
                item.Ride = withNames[item.Ride.Id];

            return (items, total);
        }

        public async Task<Ride?> GetRideDetailAsync(Guid rideId)
        {
            return await _context.Rides
                .AsNoTracking()
                .AsSplitQuery()
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.Driver)
                .Include(r => r.ExternalPassengers)
                .Include(r => r.RideRequests).ThenInclude(rr => rr.Passenger)
                .Include(r => r.Messages).ThenInclude(m => m.Sender)
                .FirstOrDefaultAsync(r => r.Id == rideId);
        }

        public async Task<List<AdminRatingRow>> GetRatingsForRideAsync(Guid rideId)
        {
            return await RatingRows(_context.Ratings.AsNoTracking().Where(r => r.RideId == rideId))
                .OrderByDescending(x => x.Rating.CreatedAt)
                .ToListAsync();
        }

        public async Task<(List<AdminRatingRow> Items, int Total)> SearchRatingsAsync(string? search, int page, int pageSize)
        {
            var query = RatingRows(_context.Ratings.AsNoTracking());

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = $"%{search.Trim()}%";
                query = query.Where(x =>
                    EF.Functions.ILike(x.FromUserName, term) ||
                    EF.Functions.ILike(x.ToUserName, term) ||
                    EF.Functions.ILike(x.Rating.Comment ?? "", term));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.Rating.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task DeleteRideAsync(Guid rideId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            await _context.RideChatReads.Where(x => x.RideId == rideId).ExecuteDeleteAsync();
            await _context.RideMessages.Where(x => x.RideId == rideId).ExecuteDeleteAsync();
            await _context.Ratings.Where(x => x.RideId == rideId).ExecuteDeleteAsync();
            await _context.RideRequests.Where(x => x.RideId == rideId).ExecuteDeleteAsync();
            await _context.ExternalPassengers.Where(x => x.RideId == rideId).ExecuteDeleteAsync();
            // notifications about the ride would link to a ride that no longer exists
            await _context.Notifications.Where(x => x.RideId == rideId).ExecuteDeleteAsync();
            await _context.Rides.Where(x => x.Id == rideId).ExecuteDeleteAsync();

            await transaction.CommitAsync();
        }

        public async Task<RideMessage?> GetMessageAsync(Guid messageId)
        {
            return await _context.RideMessages
                .AsNoTracking()
                .Include(m => m.Sender)
                .FirstOrDefaultAsync(m => m.Id == messageId);
        }

        public async Task<bool> DeleteMessageAsync(Guid messageId)
        {
            return await _context.RideMessages.Where(m => m.Id == messageId).ExecuteDeleteAsync() == 1;
        }

        public async Task<AdminRatingRow?> GetRatingRowAsync(Guid ratingId)
        {
            return await RatingRows(_context.Ratings.AsNoTracking().Where(r => r.Id == ratingId)).FirstOrDefaultAsync();
        }

        public async Task<bool> DeleteRatingAsync(Guid ratingId)
        {
            return await _context.Ratings.Where(r => r.Id == ratingId).ExecuteDeleteAsync() == 1;
        }

        public async Task DeletePersonalDataAsync(Guid userId)
        {
            await _context.Notifications.Where(n => n.UserId == userId).ExecuteDeleteAsync();
            await _context.RefreshTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync();
            await _context.RideChatReads.Where(x => x.UserId == userId).ExecuteDeleteAsync();
            await _context.UserBlocks.Where(x => x.BlockerId == userId || x.BlockedId == userId).ExecuteDeleteAsync();
            await _context.RideAlerts.Where(x => x.UserId == userId).ExecuteDeleteAsync();
            await _context.WaitlistEntries.Where(x => x.UserId == userId).ExecuteDeleteAsync();
            await _context.SavedCars.Where(x => x.UserId == userId).ExecuteDeleteAsync();
        }

        public async Task<List<User>> GetExpiredSuspensionsAsync(DateTime now)
        {
            return await _context.Users
                .Where(u => u.IsSuspended && !u.IsDeleted && u.SuspendedUntil != null && u.SuspendedUntil <= now)
                .ToListAsync();
        }

        public async Task<Guid?> GetLastActingAdminAsync(string action, Guid targetId)
        {
            return await _context.AdminAuditLogs
                .Where(l => l.Action == action && l.TargetId == targetId)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => (Guid?)l.AdminId)
                .FirstOrDefaultAsync();
        }

        public async Task AddAuditAsync(AdminAuditLog log)
        {
            _context.AdminAuditLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        public async Task<(List<AdminAuditRow> Items, int Total)> GetAuditLogAsync(int page, int pageSize)
        {
            var total = await _context.AdminAuditLogs.CountAsync();

            var items = await _context.AdminAuditLogs
                .AsNoTracking()
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new AdminAuditRow
                {
                    Log = l,
                    AdminName = l.Admin.Name + " " + l.Admin.LastName
                })
                .ToListAsync();

            return (items, total);
        }
    }
}
