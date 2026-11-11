using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Admin;
using RideVasil.Services.DTOs.Reports;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class ReportService : IReportService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        private const int MaxCommentLength = 500;
        private const int MaxNoteLength = 500;
        private const int MaxPageSize = 100;

        private readonly IUserReportRepository _reportRepository;
        private readonly IUserRepository _userRepository;
        private readonly IAdminRepository _adminRepository;
        private readonly INotificationService _notificationService;

        public ReportService(
            IUserReportRepository reportRepository,
            IUserRepository userRepository,
            IAdminRepository adminRepository,
            INotificationService notificationService,
            TimeProvider time)
        {
            _time = time;
            _reportRepository = reportRepository;
            _userRepository = userRepository;
            _adminRepository = adminRepository;
            _notificationService = notificationService;
        }

        public async Task CreateAsync(Guid reporterId, CreateReportRequest request)
        {
            if (!Enum.IsDefined(request.Reason))
                throw new BadRequestException("Please choose a reason");

            var comment = request.Comment?.Trim();
            if (string.IsNullOrEmpty(comment))
                comment = null;

            if (comment?.Length > MaxCommentLength)
                throw new BadRequestException($"The comment can be at most {MaxCommentLength} characters");

            if (request.Reason == ReportReason.Other && comment == null)
                throw new BadRequestException("Please describe what happened");

            if (request.ReportedUserId == reporterId)
                throw new BadRequestException("You can't report yourself");

            var reported = await _userRepository.GetByIdAsync(request.ReportedUserId);

            // admins and closed accounts can't be reported
            if (reported == null || reported.Role != UserRole.User || reported.IsDeleted)
                throw new NotFoundException("User not found");

            if (await _reportRepository.HasOpenReportAsync(reporterId, reported.Id))
                throw new BadRequestException("You already reported this user. Our team will review it.");

            try
            {
                await _reportRepository.AddAsync(new UserReport
                {
                    Id = Guid.NewGuid(),
                    ReporterId = reporterId,
                    ReportedUserId = reported.Id,
                    Reason = request.Reason,
                    Comment = comment,
                    Status = ReportStatus.Open,
                    CreatedAt = UtcNow
                });
            }
            catch (DbUpdateException)
            {
                // double click: the unique index allows one open report per reporter and user
                throw new BadRequestException("You already reported this user. Our team will review it.");
            }
        }

        public async Task<PagedResponse<AdminReportItem>> GetReportsAsync(ReportStatus? status, string? search, int page, int pageSize)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, MaxPageSize);

            var (items, total) = await _reportRepository.SearchAsync(status, search, page, pageSize);

            return new PagedResponse<AdminReportItem>
            {
                Items = items.Select(ToItem).ToList(),
                Total = total,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<int> CountOpenAsync() => await _reportRepository.CountOpenAsync();

        public async Task CloseAsync(Guid adminId, Guid reportId, CloseReportRequest request)
        {
            if (request.Status != ReportStatus.Resolved && request.Status != ReportStatus.Dismissed)
                throw new BadRequestException("A report can be resolved or dismissed");

            var note = request.Note?.Trim();
            if (string.IsNullOrEmpty(note))
                note = null;
            else if (note.Length > MaxNoteLength)
                note = note[..MaxNoteLength];

            var row = await _reportRepository.GetRowAsync(reportId) ?? throw new NotFoundException("Report not found");

            if (!await _reportRepository.TryCloseAsync(reportId, request.Status, adminId, note))
                throw new BadRequestException("This report was already closed");

            var reportedName = row.ReportedUserName.Trim();

            // a neutral thank-you; it never says what action was taken
            await _notificationService.NotifyAsync(
                new[] { row.Report.ReporterId },
                NotificationTypes.ReportReviewed,
                $"Thanks for your report about {reportedName}. Our team has reviewed it.",
                null,
                null);

            var resolved = request.Status == ReportStatus.Resolved;
            await _adminRepository.AddAuditAsync(new AdminAuditLog
            {
                Id = Guid.NewGuid(),
                AdminId = adminId,
                Action = resolved ? AdminActions.ResolveReport : AdminActions.DismissReport,
                TargetType = "User",
                TargetId = row.Report.ReportedUserId,
                Details = Truncate($"Report by {row.ReporterName.Trim()} about {reportedName} ({row.Report.Reason})" +
                                   (note == null ? "" : $" - note: {note}")),
                CreatedAt = UtcNow
            });
        }

        private static string Truncate(string text) => text.Length > 500 ? text[..500] : text;

        private static AdminReportItem ToItem(UserReportRow row) => new()
        {
            Id = row.Report.Id,
            ReporterId = row.Report.ReporterId,
            ReporterName = row.ReporterName.Trim(),
            ReporterEmail = row.ReporterEmail,
            ReportedUserId = row.Report.ReportedUserId,
            ReportedUserName = row.ReportedUserName.Trim(),
            ReportedUserEmail = row.ReportedUserEmail,
            ReportedUserIsSuspended = row.ReportedUserIsSuspended,
            ReportedUserIsDeleted = row.ReportedUserIsDeleted,
            Reason = row.Report.Reason,
            Comment = row.Report.Comment,
            Status = row.Report.Status,
            CreatedAt = row.Report.CreatedAt,
            ReviewedAt = row.Report.ReviewedAt,
            ReviewedByName = row.ReviewedByName?.Trim(),
            AdminNote = row.Report.AdminNote,
            SharedRides = row.SharedRides,
            ReportsAboutUser = row.ReportsAboutUser
        };
    }
}
