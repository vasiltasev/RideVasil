using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    // A report plus numbers the admin needs to judge it
    public class UserReportRow
    {
        public UserReport Report { get; set; } = null!;

        public string ReporterName { get; set; } = string.Empty;
        public string ReporterEmail { get; set; } = string.Empty;

        public string ReportedUserName { get; set; } = string.Empty;
        public string ReportedUserEmail { get; set; } = string.Empty;
        public bool ReportedUserIsSuspended { get; set; }
        public bool ReportedUserIsDeleted { get; set; }

        public string? ReviewedByName { get; set; }

        // rides where both were on board (driver or accepted passenger)
        public int SharedRides { get; set; }

        // all reports about the reported user, this one included
        public int ReportsAboutUser { get; set; }
    }

    public interface IUserReportRepository
    {
        Task AddAsync(UserReport report);

        Task<bool> HasOpenReportAsync(Guid reporterId, Guid reportedUserId);

        // status null = all; search = either user's name or email, or words in the comment
        Task<(List<UserReportRow> Items, int Total)> SearchAsync(ReportStatus? status, string? search, int page, int pageSize);

        Task<UserReportRow?> GetRowAsync(Guid reportId);

        Task<int> CountOpenAsync();

        // closes the report only if it is still open; false if someone closed it meanwhile
        Task<bool> TryCloseAsync(Guid reportId, ReportStatus status, Guid adminId, string? note);
    }
}
