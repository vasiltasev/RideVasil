using RideVasil.Domain.Enums;
using RideVasil.Services.DTOs.Admin;
using RideVasil.Services.DTOs.Reports;

namespace RideVasil.Services.Interfaces
{
    public interface IReportService
    {
        // a user reports another user
        Task CreateAsync(Guid reporterId, CreateReportRequest request);

        // admin
        Task<PagedResponse<AdminReportItem>> GetReportsAsync(ReportStatus? status, string? search, int page, int pageSize);

        Task<int> CountOpenAsync();

        Task CloseAsync(Guid adminId, Guid reportId, CloseReportRequest request);
    }
}
