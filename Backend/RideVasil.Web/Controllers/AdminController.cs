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
        private readonly IFileStorage _fileStorage;
        private readonly IReportService _reportService;

        public AdminController(IAdminService adminService, IFileStorage fileStorage, IReportService reportService)
        {
            _adminService = adminService;
            _reportService = reportService;
            _fileStorage = fileStorage;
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
        public async Task<IActionResult> SuspendUser(Guid userId, [FromBody] SuspendUserRequest? request)
        {
            await _adminService.SuspendUserAsync(AdminId, userId, request?.Reason, request?.Days);
            return NoContent();
        }

        // a message from Ride Fixer to this user (bell + email)
        [HttpPost("users/{userId:guid}/message")]
        public async Task<IActionResult> MessageUser(Guid userId, [FromBody] UserMessageRequest request)
        {
            await _adminService.SendUserMessageAsync(AdminId, userId, request);
            return NoContent();
        }

        // correct name, phone, gender or date of birth (not the email)
        [HttpPut("users/{userId:guid}")]
        public async Task<IActionResult> UpdateUser(Guid userId, [FromBody] UpdateUserRequest request)
        {
            await _adminService.UpdateUserAsync(AdminId, userId, request);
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
            _fileStorage.Delete(oldPicture);
            return NoContent();
        }

        // ---------------- admin accounts

        // GET api/admin/admins - every admin account that wasn't removed
        [HttpGet("admins")]
        public async Task<IActionResult> GetAdmins()
            => Ok(await _adminService.GetAdminsAsync(AdminId));

        // POST api/admin/admins - a new admin account with a temporary password (shown once)
        [HttpPost("admins")]
        public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminRequest request)
            => Ok(await _adminService.CreateAdminAsync(AdminId, request));

        // DELETE api/admin/admins/{id} - not yourself, and never the last admin
        [HttpDelete("admins/{adminId:guid}")]
        public async Task<IActionResult> RemoveAdmin(Guid adminId)
        {
            await _adminService.RemoveAdminAsync(AdminId, adminId);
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

    }
}
