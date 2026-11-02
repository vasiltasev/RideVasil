using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Domain.Enums;
using RideVasil.Services.DTOs.Admin;
using RideVasil.Services.DTOs.Reports;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    // The admin area. Only the admin account can call these; regular users get 403.
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;
        private readonly IWebHostEnvironment _environment;
        private readonly IReportService _reportService;

        public AdminController(IAdminService adminService, IWebHostEnvironment environment, IReportService reportService)
        {
            _adminService = adminService;
            _reportService = reportService;
            _environment = environment;
        }

        private Guid AdminId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // ---------------- dashboard

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats() => Ok(await _adminService.GetStatsAsync());

        [HttpPost("announcements")]
        public async Task<IActionResult> SendAnnouncement([FromBody] AnnouncementRequest request)
            => Ok(await _adminService.SendAnnouncementAsync(AdminId, request));

        [HttpGet("audit-log")]
        public async Task<IActionResult> GetAuditLog(int page = 1, int pageSize = 30)
            => Ok(await _adminService.GetAuditLogAsync(page, pageSize));

        // ---------------- users

        // status: all | active | suspended | deleted
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers(string? search, string? status, int page = 1, int pageSize = 20)
            => Ok(await _adminService.GetUsersAsync(search, status, page, pageSize));

        [HttpGet("users/{userId:guid}")]
        public async Task<IActionResult> GetUser(Guid userId) => Ok(await _adminService.GetUserAsync(userId));

        [HttpPost("users/{userId:guid}/suspend")]
        public async Task<IActionResult> SuspendUser(Guid userId, [FromBody] AdminReasonRequest? request)
        {
            await _adminService.SuspendUserAsync(AdminId, userId, request?.Reason);
            return NoContent();
        }

        [HttpPost("users/{userId:guid}/unsuspend")]
        public async Task<IActionResult> UnsuspendUser(Guid userId)
        {
            await _adminService.UnsuspendUserAsync(AdminId, userId);
            return NoContent();
        }

        [HttpPost("users/{userId:guid}/reset-password")]
        public async Task<IActionResult> ResetPassword(Guid userId)
            => Ok(await _adminService.ResetPasswordAsync(AdminId, userId));

        // anonymizes the account (see AdminService.DeleteUserAsync)
        [HttpDelete("users/{userId:guid}")]
        public async Task<IActionResult> DeleteUser(Guid userId, [FromQuery] string? reason)
        {
            var oldPicture = await _adminService.DeleteUserAsync(AdminId, userId, reason);
            DeleteUploadedFile(oldPicture);
            return NoContent();
        }

        // ---------------- rides and chats

        // status: 0 Created, 1 Active, 2 Completed, 3 Cancelled (empty = all)
        [HttpGet("rides")]
        public async Task<IActionResult> GetRides(string? search, RideStatus? status, int page = 1, int pageSize = 20)
            => Ok(await _adminService.GetRidesAsync(search, status, page, pageSize));

        [HttpGet("rides/{rideId:guid}")]
        public async Task<IActionResult> GetRide(Guid rideId) => Ok(await _adminService.GetRideAsync(rideId));

        [HttpPost("rides/{rideId:guid}/cancel")]
        public async Task<IActionResult> CancelRide(Guid rideId, [FromBody] AdminReasonRequest? request)
        {
            await _adminService.CancelRideAsync(AdminId, rideId, request?.Reason);
            return NoContent();
        }

        [HttpDelete("rides/{rideId:guid}")]
        public async Task<IActionResult> DeleteRide(Guid rideId, [FromQuery] string? reason)
        {
            await _adminService.DeleteRideAsync(AdminId, rideId, reason);
            return NoContent();
        }

        [HttpPost("rides/{rideId:guid}/requests/{requestId:guid}/remove")]
        public async Task<IActionResult> RemovePassenger(Guid rideId, Guid requestId, [FromBody] AdminReasonRequest? request)
        {
            await _adminService.RemovePassengerAsync(AdminId, rideId, requestId, request?.Reason);
            return NoContent();
        }

        [HttpDelete("messages/{messageId:guid}")]
        public async Task<IActionResult> DeleteMessage(Guid messageId)
        {
            await _adminService.DeleteMessageAsync(AdminId, messageId);
            return NoContent();
        }

        // ---------------- reviews

        [HttpGet("ratings")]
        public async Task<IActionResult> GetRatings(string? search, int page = 1, int pageSize = 20)
            => Ok(await _adminService.GetRatingsAsync(search, page, pageSize));

        [HttpDelete("ratings/{ratingId:guid}")]
        public async Task<IActionResult> DeleteRating(Guid ratingId)
        {
            await _adminService.DeleteRatingAsync(AdminId, ratingId);
            return NoContent();
        }

        // ---------------- user reports

        // status: 0 Open, 1 Resolved, 2 Dismissed (empty = all)
        [HttpGet("reports")]
        public async Task<IActionResult> GetReports(ReportStatus? status, string? search, int page = 1, int pageSize = 20)
            => Ok(await _reportService.GetReportsAsync(status, search, page, pageSize));

        [HttpGet("reports/open-count")]
        public async Task<IActionResult> GetOpenReportCount()
            => Ok(new OpenReportCountResponse { Count = await _reportService.CountOpenAsync() });

        [HttpPost("reports/{reportId:guid}/close")]
        public async Task<IActionResult> CloseReport(Guid reportId, [FromBody] CloseReportRequest request)
        {
            await _reportService.CloseAsync(AdminId, reportId, request);
            return NoContent();
        }

        // removes an old profile picture from wwwroot/uploads (only files inside that folder)
        private void DeleteUploadedFile(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/"))
                return;

            var uploads = Path.GetFullPath(Path.Combine(_environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads"));
            var file = Path.GetFullPath(Path.Combine(uploads, Path.GetFileName(url)));

            if (file.StartsWith(uploads + Path.DirectorySeparatorChar) && System.IO.File.Exists(file))
                System.IO.File.Delete(file);
        }
    }
}
