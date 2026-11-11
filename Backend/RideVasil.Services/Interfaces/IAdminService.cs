using RideVasil.Domain.Enums;
using RideVasil.Services.DTOs.Admin;

namespace RideVasil.Services.Interfaces
{
    // Everything the admin account can do. adminId is the admin performing the action (for the audit log).
    public interface IAdminService
    {
        Task<AdminStatsResponse> GetStatsAsync();

        Task<AnnouncementResponse> SendAnnouncementAsync(Guid adminId, AnnouncementRequest request);

        Task<PagedResponse<AdminAuditItem>> GetAuditLogAsync(int page, int pageSize);

        // users
        Task<PagedResponse<AdminUserListItem>> GetUsersAsync(string? search, string? status, int page, int pageSize);

        Task<AdminUserDetail> GetUserAsync(Guid userId);

        // days = 1-365 for a temporary suspension, null = until lifted
        Task SuspendUserAsync(Guid adminId, Guid userId, string? reason, int? days);

        Task UnsuspendUserAsync(Guid adminId, Guid userId);

        // background job: lifts temporary suspensions that have ended; returns how many
        Task<int> LiftExpiredSuspensionsAsync();

        // a message to one user (notification + email)
        Task SendUserMessageAsync(Guid adminId, Guid userId, UserMessageRequest request);

        // correct a user's name, phone, gender or date of birth
        Task UpdateUserAsync(Guid adminId, Guid userId, UpdateUserRequest request);

        Task<ResetPasswordResponse> ResetPasswordAsync(Guid adminId, Guid userId);

        // anonymizes the account; returns the old profile picture URL so the caller can delete the file
        Task<string?> DeleteUserAsync(Guid adminId, Guid userId, string? reason);

        // rides and chats
        Task<PagedResponse<AdminRideSummary>> GetRidesAsync(string? search, RideStatus? status, int page, int pageSize);

        Task<AdminRideDetail> GetRideAsync(Guid rideId);

        Task CancelRideAsync(Guid adminId, Guid rideId, string? reason);

        Task DeleteRideAsync(Guid adminId, Guid rideId, string? reason);

        Task RemovePassengerAsync(Guid adminId, Guid rideId, Guid rideRequestId, string? reason);

        Task DeleteMessageAsync(Guid adminId, Guid messageId);

        // reviews
        Task<PagedResponse<AdminRatingItem>> GetRatingsAsync(string? search, int page, int pageSize);

        Task DeleteRatingAsync(Guid adminId, Guid ratingId);

        // admin accounts
        Task<List<AdminAccountItem>> GetAdminsAsync(Guid currentAdminId);

        Task<CreateAdminResponse> CreateAdminAsync(Guid adminId, CreateAdminRequest request);

        Task RemoveAdminAsync(Guid adminId, Guid targetAdminId);
    }
}
