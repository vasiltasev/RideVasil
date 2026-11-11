using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    // Rows returned by the admin queries (entity + numbers computed in the database)
    public class AdminUserRow
    {
        public User User { get; set; } = null!;
        public int RidesAsDriver { get; set; }
        public int RidesAsPassenger { get; set; }
        public double? AverageRating { get; set; }
        public int RatingCount { get; set; }
    }

    public class AdminRideRow
    {
        public Ride Ride { get; set; } = null!;
        public int AcceptedCount { get; set; }
        public int PendingCount { get; set; }
        public int MessageCount { get; set; }
    }

    public class AdminRatingRow
    {
        public Rating Rating { get; set; } = null!;
        public string FromUserName { get; set; } = string.Empty;
        public string ToUserName { get; set; } = string.Empty;
        public string FromCityName { get; set; } = string.Empty;
        public string ToCityName { get; set; } = string.Empty;
    }

    public class AdminAuditRow
    {
        public AdminAuditLog Log { get; set; } = null!;
        public string AdminName { get; set; } = string.Empty;
    }

    public class AdminStats
    {
        public int Users { get; set; }
        public int NewUsersLast7Days { get; set; }
        public int SuspendedUsers { get; set; }
        public int DeletedUsers { get; set; }
        public Dictionary<RideStatus, int> RidesByStatus { get; set; } = new();
        public int UpcomingRides { get; set; }
        public int PendingRequests { get; set; }
        public int AcceptedRequests { get; set; }
        public int Messages { get; set; }
        public int MessagesLast7Days { get; set; }
        public int Ratings { get; set; }
        public double? AverageRating { get; set; }
        public int OpenReports { get; set; }
    }

    // Queries and deletes used only by the admin area
    public interface IAdminRepository
    {
        Task<AdminStats> GetStatsAsync();

        // status: "active", "suspended", "deleted" or null/"all" (admin accounts are never listed)
        Task<(List<AdminUserRow> Items, int Total)> SearchUsersAsync(string? search, string? status, int page, int pageSize);

        Task<AdminUserRow?> GetUserRowAsync(Guid userId);

        Task<List<Ride>> GetRidesByDriverAsync(Guid userId);

        Task<List<RideRequest>> GetRequestsByPassengerAsync(Guid userId);

        // ratings the user received (received = true) or gave
        Task<List<AdminRatingRow>> GetRatingsForUserAsync(Guid userId, bool received);

        // ids of normal accounts that are neither suspended nor deleted (for announcements)
        Task<List<Guid>> GetActiveUserIdsAsync();

        // search: city, driver name or email
        Task<(List<AdminRideRow> Items, int Total)> SearchRidesAsync(string? search, RideStatus? status, int page, int pageSize);

        // ride with cities, driver, requests (+ passengers), offline passengers and chat (+ senders)
        Task<Ride?> GetRideDetailAsync(Guid rideId);

        Task<List<AdminRatingRow>> GetRatingsForRideAsync(Guid rideId);

        // search: either user's name or the comment
        Task<(List<AdminRatingRow> Items, int Total)> SearchRatingsAsync(string? search, int page, int pageSize);

        // removes the ride and everything that belongs to it (one transaction)
        Task DeleteRideAsync(Guid rideId);

        Task<RideMessage?> GetMessageAsync(Guid messageId);

        Task<bool> DeleteMessageAsync(Guid messageId);

        Task<AdminRatingRow?> GetRatingRowAsync(Guid ratingId);

        Task<bool> DeleteRatingAsync(Guid ratingId);

        // personal data of a closed account: notifications, refresh tokens, chat read markers, blocks, ride alerts, waiting lists, saved cars
        Task DeletePersonalDataAsync(Guid userId);

        Task AddAuditAsync(AdminAuditLog log);

        // users whose temporary suspension has ended (SuspendedUntil in the past)
        Task<List<User>> GetExpiredSuspensionsAsync(DateTime now);

        // the admin who last did this action to this target (e.g. who suspended a user), or null
        Task<Guid?> GetLastActingAdminAsync(string action, Guid targetId);

        Task<(List<AdminAuditRow> Items, int Total)> GetAuditLogAsync(int page, int pageSize);
    }
}
