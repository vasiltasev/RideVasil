using RideVasil.Domain.Enums;

namespace RideVasil.Services.DTOs.Admin;

// Response and request types for the admin area (api/admin/...)

public class PagedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class AdminStatsResponse
{
    public int Users { get; set; }
    public int NewUsersLast7Days { get; set; }
    public int SuspendedUsers { get; set; }
    public int DeletedUsers { get; set; }
    public int CreatedRides { get; set; }
    public int ActiveRides { get; set; }
    public int CompletedRides { get; set; }
    public int CancelledRides { get; set; }
    public int UpcomingRides { get; set; }
    public int PendingRequests { get; set; }
    public int AcceptedRequests { get; set; }
    public int Messages { get; set; }
    public int MessagesLast7Days { get; set; }
    public int Ratings { get; set; }
    public double? AverageRating { get; set; }
    public int OpenReports { get; set; }
}

public class AdminUserListItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsSuspended { get; set; }
    // end of a temporary suspension; null = until lifted
    public DateTime? SuspendedUntil { get; set; }
    public bool IsDeleted { get; set; }
    public int RidesAsDriver { get; set; }
    public int RidesAsPassenger { get; set; }
    public double? AverageRating { get; set; }
    public int RatingCount { get; set; }
}

public class AdminUserDetail : AdminUserListItem
{
    public Gender Gender { get; set; }
    public DateTime DateOfBirth { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public List<AdminRideSummary> DrivenRides { get; set; } = new();
    public List<AdminPassengerRide> PassengerRides { get; set; } = new();
    public List<AdminRatingItem> RatingsReceived { get; set; } = new();
    public List<AdminRatingItem> RatingsGiven { get; set; } = new();
}

public class AdminRideSummary
{
    public Guid Id { get; set; }
    public string FromCityName { get; set; } = string.Empty;
    public string ToCityName { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public RideStatus Status { get; set; }
    public Guid DriverId { get; set; }
    public string DriverName { get; set; } = string.Empty;
    public int AvailableSeats { get; set; }
    public int AcceptedCount { get; set; }
    public int PendingCount { get; set; }
    public int MessageCount { get; set; }
    public decimal PricePerSeat { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminPassengerRide
{
    public Guid RequestId { get; set; }
    public Guid RideId { get; set; }
    public string FromCityName { get; set; } = string.Empty;
    public string ToCityName { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public RideStatus RideStatus { get; set; }
    public RideRequestStatus RequestStatus { get; set; }
    public Guid DriverId { get; set; }
    public string DriverName { get; set; } = string.Empty;
}

public class AdminRideRequestItem
{
    public Guid Id { get; set; }
    public Guid PassengerId { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? PassengerProfilePictureUrl { get; set; }
    public RideRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminMessageItem
{
    public Guid Id { get; set; }
    public Guid SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AdminRideDetail : AdminRideSummary
{
    public string? Notes { get; set; }
    public string? CarMake { get; set; }
    public string? CarModel { get; set; }
    public int CarYear { get; set; }
    public string? LicensePlate { get; set; }
    public string? CarColor { get; set; }
    public string DriverEmail { get; set; } = string.Empty;
    public List<AdminRideRequestItem> Requests { get; set; } = new();
    public List<string> ExternalPassengers { get; set; } = new();
    public List<AdminMessageItem> Messages { get; set; } = new();
    public List<AdminRatingItem> Ratings { get; set; } = new();
}

public class AdminRatingItem
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public string FromCityName { get; set; } = string.Empty;
    public string ToCityName { get; set; } = string.Empty;
    public Guid FromUserId { get; set; }
    public string FromUserName { get; set; } = string.Empty;
    public Guid ToUserId { get; set; }
    public string ToUserName { get; set; } = string.Empty;
    public int Score { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminAuditItem
{
    public Guid Id { get; set; }
    public Guid AdminId { get; set; }
    public string AdminName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// optional reason for suspend / cancel / delete / remove, shown to the user and kept in the audit log
public class AdminReasonRequest
{
    public string? Reason { get; set; }
}

// suspend: Days = 1-365 for a temporary suspension, empty = until an admin lifts it
public class SuspendUserRequest
{
    public string? Reason { get; set; }
    public int? Days { get; set; }
}

// a message from Ride Fixer to one user (bell + email)
public class UserMessageRequest
{
    public string Message { get; set; } = string.Empty;
    public string? Link { get; set; }
}

// an admin corrects a user's details (email is left to the user)
public class UpdateUserRequest
{
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public DateTime DateOfBirth { get; set; }
}

public class AnnouncementRequest
{
    public string Message { get; set; } = string.Empty;

    // optional page to open when the notification is clicked, e.g. "/help-safety"
    public string? Link { get; set; }
}

public class AnnouncementResponse
{
    public int Recipients { get; set; }
}

public class ResetPasswordResponse
{
    // shown once to the admin, who passes it on to the user
    public string TemporaryPassword { get; set; } = string.Empty;
}

// ---- admin accounts (Admin -> Admins page)

public class AdminAccountItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // the admin who is looking at the list
    public bool IsYou { get; set; }

    // the first (oldest) admin account: it can never be removed
    public bool IsMain { get; set; }
}

public class CreateAdminRequest
{
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class CreateAdminResponse
{
    public AdminAccountItem Admin { get; set; } = new();

    // shown once; the new admin logs in with it and then changes it on the Admins page
    public string TemporaryPassword { get; set; } = string.Empty;
}
