using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class UserReportRepository : IUserReportRepository
    {
        private readonly AppDbContext _context;

        public UserReportRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(UserReport report)
        {
            _context.UserReports.Add(report);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> HasOpenReportAsync(Guid reporterId, Guid reportedUserId)
        {
            return await _context.UserReports.AnyAsync(r =>
                r.ReporterId == reporterId &&
                r.ReportedUserId == reportedUserId &&
                r.Status == ReportStatus.Open);
        }

        private IQueryable<UserReportRow> Rows(IQueryable<UserReport> reports)
        {
            return reports.Select(r => new UserReportRow
            {
                Report = r,
                ReporterName = r.Reporter.Name + " " + r.Reporter.LastName,
                ReporterEmail = r.Reporter.Email,
                ReportedUserName = r.ReportedUser.Name + " " + r.ReportedUser.LastName,
                ReportedUserEmail = r.ReportedUser.Email,
                ReportedUserIsSuspended = r.ReportedUser.IsSuspended,
                ReportedUserIsDeleted = r.ReportedUser.IsDeleted,
                ReviewedByName = r.ReviewedByAdmin == null ? null : r.ReviewedByAdmin.Name + " " + r.ReviewedByAdmin.LastName,
                SharedRides = _context.Rides.Count(ride =>
                    (ride.DriverId == r.ReporterId || ride.RideRequests.Any(rr => rr.PassengerId == r.ReporterId && rr.Status == RideRequestStatus.Accepted)) &&
                    (ride.DriverId == r.ReportedUserId || ride.RideRequests.Any(rr => rr.PassengerId == r.ReportedUserId && rr.Status == RideRequestStatus.Accepted))),
                ReportsAboutUser = _context.UserReports.Count(other => other.ReportedUserId == r.ReportedUserId)
            });
        }

        public async Task<(List<UserReportRow> Items, int Total)> SearchAsync(ReportStatus? status, string? search, int page, int pageSize)
        {
            var query = _context.UserReports.AsNoTracking();

            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = $"%{search.Trim()}%";
                query = query.Where(r =>
                    EF.Functions.ILike(r.Reporter.Name + " " + r.Reporter.LastName, term) ||
                    EF.Functions.ILike(r.Reporter.Email, term) ||
                    EF.Functions.ILike(r.ReportedUser.Name + " " + r.ReportedUser.LastName, term) ||
                    EF.Functions.ILike(r.ReportedUser.Email, term) ||
                    EF.Functions.ILike(r.Comment ?? "", term));
            }

            var total = await query.CountAsync();

            // open reports oldest first (first come, first served); closed ones newest first
            var ordered = status == ReportStatus.Open
                ? query.OrderBy(r => r.CreatedAt)
                : query.OrderByDescending(r => r.CreatedAt);

            var items = await Rows(ordered)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<UserReportRow?> GetRowAsync(Guid reportId)
        {
            return await Rows(_context.UserReports.AsNoTracking().Where(r => r.Id == reportId)).FirstOrDefaultAsync();
        }

        public async Task<int> CountOpenAsync()
        {
            return await _context.UserReports.CountAsync(r => r.Status == ReportStatus.Open);
        }

        public async Task<bool> TryCloseAsync(Guid reportId, ReportStatus status, Guid adminId, string? note)
        {
            var changed = await _context.UserReports
                .Where(r => r.Id == reportId && r.Status == ReportStatus.Open)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, status)
                    .SetProperty(r => r.ReviewedAt, DateTime.UtcNow)
                    .SetProperty(r => r.ReviewedByAdminId, adminId)
                    .SetProperty(r => r.AdminNote, note));

            return changed == 1;
        }
    }
}
