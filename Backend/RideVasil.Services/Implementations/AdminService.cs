using System.Security.Cryptography;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Admin;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    // Values stored in AdminAuditLog.Action
    public static class AdminActions
    {
        public const string SuspendUser = "SuspendUser";
        public const string UnsuspendUser = "UnsuspendUser";
        public const string ResetPassword = "ResetPassword";
        public const string DeleteUser = "DeleteUser";
        public const string CancelRide = "CancelRide";
        public const string DeleteRide = "DeleteRide";
        public const string RemovePassenger = "RemovePassenger";
        public const string DeleteMessage = "DeleteMessage";
        public const string DeleteRating = "DeleteRating";
        public const string Announcement = "Announcement";
        public const string ResolveReport = "ResolveReport";
        public const string DismissReport = "DismissReport";
        public const string CreateAdmin = "CreateAdmin";
        public const string RemoveAdmin = "RemoveAdmin";
        public const string SuspensionEnded = "SuspensionEnded";
        public const string MessageUser = "MessageUser";
        public const string EditUser = "EditUser";
    }

    public class AdminService : IAdminService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        private const int MaxPageSize = 100;
        private const int MaxReasonLength = 200;
        private const int MaxAnnouncementLength = 250;
        private const int MaxSuspensionDays = 365;

        private readonly IAdminRepository _adminRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRideRepository _rideRepository;
        private readonly IRideRequestRepository _rideRequestRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly INotificationService _notificationService;
        private readonly IAccountClosureService _accountClosureService;
        private readonly IWaitlistService _waitlistService;
        private readonly IRealtimeNotifier _realtimeNotifier;
        private readonly IAccountEmailService _accountEmailService;

        public AdminService(
            IAdminRepository adminRepository,
            IUserRepository userRepository,
            IRideRepository rideRepository,
            IRideRequestRepository rideRequestRepository,
            IRefreshTokenRepository refreshTokenRepository,
            INotificationService notificationService,
            IAccountClosureService accountClosureService,
            IWaitlistService waitlistService,
            IRealtimeNotifier realtimeNotifier,
            IAccountEmailService accountEmailService,
            TimeProvider time)
        {
            _time = time;
            _accountEmailService = accountEmailService;
            _realtimeNotifier = realtimeNotifier;
            _accountClosureService = accountClosureService;
            _waitlistService = waitlistService;
            _adminRepository = adminRepository;
            _userRepository = userRepository;
            _rideRepository = rideRepository;
            _rideRequestRepository = rideRequestRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _notificationService = notificationService;
        }

        // ---------------------------------------------------------------- dashboard

        public async Task<AdminStatsResponse> GetStatsAsync()
        {
            var s = await _adminRepository.GetStatsAsync();
            int Rides(RideStatus status) => s.RidesByStatus.TryGetValue(status, out var n) ? n : 0;

            return new AdminStatsResponse
            {
                Users = s.Users,
                NewUsersLast7Days = s.NewUsersLast7Days,
                SuspendedUsers = s.SuspendedUsers,
                DeletedUsers = s.DeletedUsers,
                CreatedRides = Rides(RideStatus.Created),
                ActiveRides = Rides(RideStatus.Active),
                CompletedRides = Rides(RideStatus.Completed),
                CancelledRides = Rides(RideStatus.Cancelled),
                UpcomingRides = s.UpcomingRides,
                PendingRequests = s.PendingRequests,
                AcceptedRequests = s.AcceptedRequests,
                Messages = s.Messages,
                MessagesLast7Days = s.MessagesLast7Days,
                Ratings = s.Ratings,
                AverageRating = s.AverageRating.HasValue ? Math.Round(s.AverageRating.Value, 2) : null,
                OpenReports = s.OpenReports
            };
        }

        public async Task<AnnouncementResponse> SendAnnouncementAsync(Guid adminId, AnnouncementRequest request)
        {
            var text = request.Message?.Trim() ?? "";

            if (text.Length == 0)
                throw new BadRequestException("Announcement text is required");

            if (text.Length > MaxAnnouncementLength)
                throw new BadRequestException($"Announcement can be at most {MaxAnnouncementLength} characters");

            var link = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link.Trim();

            // only pages inside the app, e.g. "/help-safety"
            if (link != null && (!link.StartsWith('/') || link.StartsWith("//") || link.Length > 200))
                throw new BadRequestException("Link must be a page of the app, e.g. /help-safety");

            var recipients = await _adminRepository.GetActiveUserIdsAsync();

            await _notificationService.NotifyAsync(recipients, NotificationTypes.Announcement, $"Ride Fixer: {text}", link, null);

            await AuditAsync(adminId, AdminActions.Announcement, "AllUsers", null, $"{recipients.Count} recipients: {text}");

            return new AnnouncementResponse { Recipients = recipients.Count };
        }

        public async Task<PagedResponse<AdminAuditItem>> GetAuditLogAsync(int page, int pageSize)
        {
            (page, pageSize) = Paging(page, pageSize);
            var (items, total) = await _adminRepository.GetAuditLogAsync(page, pageSize);

            return Paged(items.Select(x => new AdminAuditItem
            {
                Id = x.Log.Id,
                AdminId = x.Log.AdminId,
                AdminName = x.AdminName.Trim(),
                Action = x.Log.Action,
                TargetType = x.Log.TargetType,
                TargetId = x.Log.TargetId,
                Details = x.Log.Details,
                CreatedAt = x.Log.CreatedAt
            }), total, page, pageSize);
        }

        // ---------------------------------------------------------------- users

        public async Task<PagedResponse<AdminUserListItem>> GetUsersAsync(string? search, string? status, int page, int pageSize)
        {
            (page, pageSize) = Paging(page, pageSize);
            var (items, total) = await _adminRepository.SearchUsersAsync(search, status?.ToLowerInvariant(), page, pageSize);

            return Paged(items.Select(ToListItem), total, page, pageSize);
        }

        public async Task<AdminUserDetail> GetUserAsync(Guid userId)
        {
            var row = await _adminRepository.GetUserRowAsync(userId);

            if (row == null || row.User.Role != UserRole.User)
                throw new NotFoundException("User not found");

            var driven = await _adminRepository.GetRidesByDriverAsync(userId);
            var requests = await _adminRepository.GetRequestsByPassengerAsync(userId);
            var received = await _adminRepository.GetRatingsForUserAsync(userId, received: true);
            var given = await _adminRepository.GetRatingsForUserAsync(userId, received: false);

            var u = row.User;
            var item = ToListItem(row);

            return new AdminUserDetail
            {
                Id = item.Id,
                Name = item.Name,
                LastName = item.LastName,
                Email = item.Email,
                Phone = item.Phone,
                ProfilePictureUrl = item.ProfilePictureUrl,
                CreatedAt = item.CreatedAt,
                IsSuspended = item.IsSuspended,
                SuspendedUntil = item.SuspendedUntil,
                IsDeleted = item.IsDeleted,
                RidesAsDriver = item.RidesAsDriver,
                RidesAsPassenger = item.RidesAsPassenger,
                AverageRating = item.AverageRating,
                RatingCount = item.RatingCount,
                Gender = u.Gender,
                DateOfBirth = u.DateOfBirth,
                SuspendedAt = u.SuspendedAt,
                DeletedAt = u.DeletedAt,
                DrivenRides = driven.Select(r => new AdminRideSummary
                {
                    Id = r.Id,
                    FromCityName = r.FromCity?.Name ?? "",
                    ToCityName = r.ToCity?.Name ?? "",
                    DepartureTime = r.DepartureTime,
                    Status = r.Status,
                    DriverId = r.DriverId,
                    DriverName = FullName(u),
                    AvailableSeats = r.AvailableSeats,
                    AcceptedCount = r.RideRequests.Count(rr => rr.Status == RideRequestStatus.Accepted),
                    PendingCount = r.RideRequests.Count(rr => rr.Status == RideRequestStatus.Pending),
                    PricePerSeat = r.PricePerSeat,
                    CreatedAt = r.CreatedAt
                }).ToList(),
                PassengerRides = requests.Select(rr => new AdminPassengerRide
                {
                    RequestId = rr.Id,
                    RideId = rr.RideId,
                    FromCityName = rr.Ride.FromCity?.Name ?? "",
                    ToCityName = rr.Ride.ToCity?.Name ?? "",
                    DepartureTime = rr.Ride.DepartureTime,
                    RideStatus = rr.Ride.Status,
                    RequestStatus = rr.Status,
                    DriverId = rr.Ride.DriverId,
                    DriverName = FullName(rr.Ride.Driver)
                }).ToList(),
                RatingsReceived = received.Select(ToRatingItem).ToList(),
                RatingsGiven = given.Select(ToRatingItem).ToList()
            };
        }

        public async Task SuspendUserAsync(Guid adminId, Guid userId, string? reason, int? days)
        {
            var user = await GetMemberAsync(userId);

            if (user.IsSuspended)
                throw new BadRequestException("User is already suspended");

            if (days != null && (days < 1 || days > MaxSuspensionDays))
                throw new BadRequestException($"Suspension length must be 1-{MaxSuspensionDays} days, or empty for 'until lifted'");

            user.IsSuspended = true;
            user.SuspendedAt = UtcNow;
            user.SuspendedUntil = days == null ? null : UtcNow.AddDays(days.Value);
            await _userRepository.UpdateAsync(user);

            // log them out everywhere; their current login token stops working on the next request too
            await _refreshTokenRepository.RevokeAllForUserAsync(userId);

            var length = days == null ? " - until lifted" : $" - for {days} day{(days == 1 ? "" : "s")} (until {LocalDateTime(user.SuspendedUntil!.Value)})";
            await AuditAsync(adminId, AdminActions.SuspendUser, "User", userId, Describe(user) + length + ReasonSuffix(reason));
        }

        public async Task UnsuspendUserAsync(Guid adminId, Guid userId)
        {
            var user = await GetMemberAsync(userId);

            if (!user.IsSuspended)
                throw new BadRequestException("User is not suspended");

            user.IsSuspended = false;
            user.SuspendedAt = null;
            user.SuspendedUntil = null;
            await _userRepository.UpdateAsync(user);

            await AuditAsync(adminId, AdminActions.UnsuspendUser, "User", userId, Describe(user));
        }

        public async Task<int> LiftExpiredSuspensionsAsync()
        {
            var expired = await _adminRepository.GetExpiredSuspensionsAsync(UtcNow);

            foreach (var user in expired)
            {
                user.IsSuspended = false;
                user.SuspendedAt = null;
                user.SuspendedUntil = null;
                await _userRepository.UpdateAsync(user);

                await _notificationService.NotifyAsync(new[] { user.Id }, NotificationTypes.AccountReactivated,
                    "Your suspension has ended. Your account is active again.", "/", null);

                // logged under the admin who suspended them (the audit log needs an admin)
                var suspendedBy = await _adminRepository.GetLastActingAdminAsync(AdminActions.SuspendUser, user.Id);
                if (suspendedBy != null)
                    await AuditAsync(suspendedBy.Value, AdminActions.SuspensionEnded, "User", user.Id, Describe(user) + " - temporary suspension ended automatically");
            }

            return expired.Count;
        }

        public async Task SendUserMessageAsync(Guid adminId, Guid userId, UserMessageRequest request)
        {
            var user = await GetMemberAsync(userId);
            var text = request.Message?.Trim() ?? "";

            if (text.Length == 0)
                throw new BadRequestException("Message text is required");

            if (text.Length > MaxAnnouncementLength)
                throw new BadRequestException($"Message can be at most {MaxAnnouncementLength} characters");

            var link = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link.Trim();

            // only pages inside the app, e.g. "/help-safety"
            if (link != null && (!link.StartsWith('/') || link.StartsWith("//") || link.Length > 200))
                throw new BadRequestException("Link must be a page of the app, e.g. /help-safety");

            await _notificationService.NotifyAsync(new[] { userId }, NotificationTypes.AdminMessage, $"Message from Ride Fixer: {text}", link, null);

            // also by email (sent in the background; a failed email doesn't undo the notification)
            await _accountEmailService.SendAdminMessageAsync(user, text, link);

            await AuditAsync(adminId, AdminActions.MessageUser, "User", userId, $"{Describe(user)}: {text}");
        }

        public async Task UpdateUserAsync(Guid adminId, Guid userId, UpdateUserRequest request)
        {
            var user = await GetMemberAsync(userId);

            // the same rules as registering
            var name = InputRules.Name(request.Name, "First name");
            var lastName = InputRules.Name(request.LastName, "Last name");
            var phone = InputRules.Phone(request.Phone);
            var dateOfBirth = InputRules.DateOfBirth(request.DateOfBirth);

            if (!Enum.IsDefined(request.Gender))
                throw new BadRequestException("Please choose a gender");

            var changes = new List<string>();
            void Track(string field, string before, string after)
            {
                if (before != after) changes.Add($"{field}: {before} -> {after}");
            }

            Track("first name", user.Name, name);
            Track("last name", user.LastName, lastName);
            Track("phone", user.Phone, phone);
            Track("gender", user.Gender.ToString(), request.Gender.ToString());
            Track("date of birth", user.DateOfBirth.ToString("yyyy-MM-dd"), dateOfBirth.ToString("yyyy-MM-dd"));

            if (changes.Count == 0)
                throw new BadRequestException("Nothing was changed");

            var before = Describe(user);

            user.Name = name;
            user.LastName = lastName;
            user.Phone = phone;
            user.Gender = request.Gender;
            user.DateOfBirth = dateOfBirth;
            await _userRepository.UpdateAsync(user);

            await AuditAsync(adminId, AdminActions.EditUser, "User", userId, $"{before} - {string.Join("; ", changes)}");
        }

        public async Task<ResetPasswordResponse> ResetPasswordAsync(Guid adminId, Guid userId)
        {
            var user = await GetMemberAsync(userId);
            var temporary = GenerateTemporaryPassword();

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporary);
            await _userRepository.UpdateAsync(user);
            await _refreshTokenRepository.RevokeAllForUserAsync(userId);

            await AuditAsync(adminId, AdminActions.ResetPassword, "User", userId, Describe(user));

            return new ResetPasswordResponse { TemporaryPassword = temporary };
        }

        public async Task<string?> DeleteUserAsync(Guid adminId, Guid userId, string? reason)
        {
            var user = await GetMemberAsync(userId);
            var description = Describe(user);
            var reasonText = ReasonSuffix(reason);

            // the same steps as when users delete their own account
            var oldPicture = await _accountClosureService.CloseAccountAsync(user);

            await AuditAsync(adminId, AdminActions.DeleteUser, "User", userId, description + reasonText);

            return oldPicture;
        }

        // ---------------------------------------------------------------- rides and chats

        public async Task<PagedResponse<AdminRideSummary>> GetRidesAsync(string? search, RideStatus? status, int page, int pageSize)
        {
            (page, pageSize) = Paging(page, pageSize);
            var (items, total) = await _adminRepository.SearchRidesAsync(search, status, page, pageSize);

            return Paged(items.Select(x => new AdminRideSummary
            {
                Id = x.Ride.Id,
                FromCityName = x.Ride.FromCity?.Name ?? "",
                ToCityName = x.Ride.ToCity?.Name ?? "",
                DepartureTime = x.Ride.DepartureTime,
                Status = x.Ride.Status,
                DriverId = x.Ride.DriverId,
                DriverName = FullName(x.Ride.Driver),
                AvailableSeats = x.Ride.AvailableSeats,
                AcceptedCount = x.AcceptedCount,
                PendingCount = x.PendingCount,
                MessageCount = x.MessageCount,
                PricePerSeat = x.Ride.PricePerSeat,
                CreatedAt = x.Ride.CreatedAt
            }), total, page, pageSize);
        }

        public async Task<AdminRideDetail> GetRideAsync(Guid rideId)
        {
            var ride = await _adminRepository.GetRideDetailAsync(rideId)
                ?? throw new NotFoundException("Ride not found");

            var ratings = await _adminRepository.GetRatingsForRideAsync(rideId);

            return new AdminRideDetail
            {
                Id = ride.Id,
                FromCityName = ride.FromCity?.Name ?? "",
                ToCityName = ride.ToCity?.Name ?? "",
                DepartureTime = ride.DepartureTime,
                Status = ride.Status,
                DriverId = ride.DriverId,
                DriverName = FullName(ride.Driver),
                DriverEmail = ride.Driver?.Email ?? "",
                AvailableSeats = ride.AvailableSeats,
                AcceptedCount = ride.RideRequests.Count(rr => rr.Status == RideRequestStatus.Accepted),
                PendingCount = ride.RideRequests.Count(rr => rr.Status == RideRequestStatus.Pending),
                MessageCount = ride.Messages.Count,
                PricePerSeat = ride.PricePerSeat,
                CreatedAt = ride.CreatedAt,
                Notes = ride.Notes,
                CarMake = ride.CarMake,
                CarModel = ride.CarModel,
                CarYear = ride.CarYear,
                LicensePlate = ride.LicensePlate,
                CarColor = ride.CarColor,
                Requests = ride.RideRequests
                    .OrderBy(rr => rr.CreatedAt)
                    .Select(rr => new AdminRideRequestItem
                    {
                        Id = rr.Id,
                        PassengerId = rr.PassengerId,
                        PassengerName = FullName(rr.Passenger),
                        PassengerProfilePictureUrl = rr.Passenger?.ProfilePictureUrl,
                        Status = rr.Status,
                        CreatedAt = rr.CreatedAt
                    }).ToList(),
                ExternalPassengers = ride.ExternalPassengers.Select(p => $"{p.Name} {p.LastName}".Trim()).ToList(),
                Messages = ride.Messages
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new AdminMessageItem
                    {
                        Id = m.Id,
                        SenderId = m.SenderId,
                        SenderName = FullName(m.Sender),
                        Text = m.Text,
                        CreatedAt = m.CreatedAt
                    }).ToList(),
                Ratings = ratings.Select(ToRatingItem).ToList()
            };
        }

        public async Task CancelRideAsync(Guid adminId, Guid rideId, string? reason)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId) ?? throw new NotFoundException("Ride not found");

            if (ride.Status != RideStatus.Created && ride.Status != RideStatus.Active)
                throw new BadRequestException("Only rides that haven't finished can be cancelled");

            if (!await _rideRepository.TryChangeStatusAsync(ride.Id, ride.Status, RideStatus.Cancelled))
                throw new BadRequestException("The ride was just changed. Please refresh and try again.");

            var route = NotificationService.Route(ride);
            var passengers = (await _rideRequestRepository.GetByRideIdAsync(rideId))
                .Where(r => r.Status == RideRequestStatus.Accepted || r.Status == RideRequestStatus.Pending)
                .Select(r => r.PassengerId);

            var message = $"The ride {route} was cancelled by Ride Fixer support.{UserReason(reason)}";
            await _notificationService.NotifyAsync(passengers, NotificationTypes.RideCancelled, message, "/", ride.Id);
            await _notificationService.NotifyAsync(new[] { ride.DriverId }, NotificationTypes.RideCancelled, message, "/my-rides", ride.Id);

            await _waitlistService.NotifyRideCancelledAsync(ride);

            await AuditAsync(adminId, AdminActions.CancelRide, "Ride", rideId, $"{route}, driver {FullName(ride.Driver)}{ReasonSuffix(reason)}");
        }

        public async Task DeleteRideAsync(Guid adminId, Guid rideId, string? reason)
        {
            var ride = await _rideRepository.GetByIdAsync(rideId) ?? throw new NotFoundException("Ride not found");
            var route = NotificationService.Route(ride);

            // tell people about rides that hadn't happened yet (completed/cancelled ones just disappear)
            if (ride.Status == RideStatus.Created || ride.Status == RideStatus.Active)
            {
                var passengers = (await _rideRequestRepository.GetByRideIdAsync(rideId))
                    .Where(r => r.Status == RideRequestStatus.Accepted || r.Status == RideRequestStatus.Pending)
                    .Select(r => r.PassengerId)
                    .Append(ride.DriverId);

                // no rideId: these notifications must survive the ride being deleted
                await _notificationService.NotifyAsync(passengers, NotificationTypes.RideCancelled,
                    $"The ride {route} was removed by Ride Fixer support.{UserReason(reason)}", "/", null);

                // people on its waiting list too (their entries are deleted with the ride)
                await _waitlistService.NotifyRideCancelledAsync(ride, rideDeleted: true);
            }

            await _adminRepository.DeleteRideAsync(rideId);

            await AuditAsync(adminId, AdminActions.DeleteRide, "Ride", rideId,
                $"{route} on {ride.DepartureTime:yyyy-MM-dd HH:mm} UTC, driver {FullName(ride.Driver)}{ReasonSuffix(reason)}");
        }

        public async Task RemovePassengerAsync(Guid adminId, Guid rideId, Guid rideRequestId, string? reason)
        {
            var request = await _rideRequestRepository.GetByIdAsync(rideRequestId);

            if (request == null || request.RideId != rideId)
                throw new NotFoundException("Ride request not found");

            if (request.Status == RideRequestStatus.Rejected)
                throw new BadRequestException("This passenger is not on the ride");

            var ride = await _rideRepository.GetByIdAsync(rideId) ?? throw new NotFoundException("Ride not found");

            if (!await _rideRequestRepository.TryRejectAsync(request.Id, rideId, request.Status))
                throw new BadRequestException("The request was just changed. Please refresh and try again.");

            var route = NotificationService.Route(ride);
            var passenger = await _userRepository.GetByIdAsync(request.PassengerId);

            await _notificationService.NotifyAsync(new[] { request.PassengerId }, NotificationTypes.RemovedFromRide,
                $"You were removed from the ride {route} by Ride Fixer support.{UserReason(reason)}", "/my-requests", rideId);

            if (request.Status == RideRequestStatus.Accepted)
            {
                await _notificationService.NotifyAsync(new[] { ride.DriverId }, NotificationTypes.PassengerLeft,
                    $"Ride Fixer support removed {FullName(passenger)} from your ride {route}", "/my-rides", rideId);

                // their seat is free again
                await _waitlistService.NotifySeatFreedAsync(rideId);
            }

            await AuditAsync(adminId, AdminActions.RemovePassenger, "Ride", rideId,
                $"{FullName(passenger)} removed from {route}{ReasonSuffix(reason)}");
        }

        public async Task DeleteMessageAsync(Guid adminId, Guid messageId)
        {
            var message = await _adminRepository.GetMessageAsync(messageId) ?? throw new NotFoundException("Message not found");

            await _adminRepository.DeleteMessageAsync(messageId);

            // remove it from everyone's open chat right away (otherwise it stays until they reload)
            try
            {
                var ride = await _rideRepository.GetByIdAsync(message.RideId);
                if (ride != null)
                {
                    var members = (await _rideRequestRepository.GetAcceptedPassengerIds(message.RideId)).Append(ride.DriverId);
                    await _realtimeNotifier.MessageDeletedAsync(members, message.RideId, messageId);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Live message delete push failed: {ex.Message}");
            }

            var preview = message.Text.Length > 120 ? message.Text[..120] + "…" : message.Text;
            await AuditAsync(adminId, AdminActions.DeleteMessage, "Message", messageId,
                $"by {FullName(message.Sender)} in ride {message.RideId}: \"{preview}\"");
        }

        // ---------------------------------------------------------------- reviews

        public async Task<PagedResponse<AdminRatingItem>> GetRatingsAsync(string? search, int page, int pageSize)
        {
            (page, pageSize) = Paging(page, pageSize);
            var (items, total) = await _adminRepository.SearchRatingsAsync(search, page, pageSize);

            return Paged(items.Select(ToRatingItem), total, page, pageSize);
        }

        public async Task DeleteRatingAsync(Guid adminId, Guid ratingId)
        {
            var rating = await _adminRepository.GetRatingRowAsync(ratingId);

            if (rating == null || !await _adminRepository.DeleteRatingAsync(ratingId))
                throw new NotFoundException("Rating not found");

            await AuditAsync(adminId, AdminActions.DeleteRating, "Rating", ratingId,
                $"{rating.Rating.Score}★ from {rating.FromUserName} to {rating.ToUserName}: \"{rating.Rating.Comment}\"");
        }

        // ---------------------------------------------------------------- helpers

        // a normal account (admins can't be changed from the admin pages)
        // ---------------------------------------------------------------- admin accounts

        public async Task<List<AdminAccountItem>> GetAdminsAsync(Guid currentAdminId)
        {
            var admins = await _userRepository.GetActiveAdminsAsync();
            var mainId = admins.FirstOrDefault()?.Id;

            return admins.Select(a => new AdminAccountItem
            {
                IsMain = a.Id == mainId,
                Id = a.Id,
                Name = a.Name,
                LastName = a.LastName,
                Email = a.Email,
                CreatedAt = a.CreatedAt,
                IsYou = a.Id == currentAdminId
            }).ToList();
        }

        public async Task<CreateAdminResponse> CreateAdminAsync(Guid adminId, CreateAdminRequest request)
        {
            var name = InputRules.Name(request.Name, "First name");
            var lastName = InputRules.Name(request.LastName, "Last name");
            var email = InputRules.Email(request.Email);

            // admin accounts are separate: a normal user's account is never turned into an admin
            if (await _userRepository.GetByEmailAsync(email) != null)
                throw new BadRequestException("An account with this email already exists. Use a different email for the admin account.");

            var temporary = GenerateTemporaryPassword();
            var admin = new User
            {
                Id = Guid.NewGuid(),
                Name = name,
                LastName = lastName,
                Email = email,
                Phone = "",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporary),
                Role = UserRole.Admin,
                EmailConfirmed = true,
                EmailConfirmedAt = UtcNow,
                DateOfBirth = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                CreatedAt = UtcNow
            };

            try
            {
                await _userRepository.AddAsync(admin);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                // the same email added at the same moment (unique email index)
                throw new BadRequestException("An account with this email already exists. Use a different email for the admin account.");
            }

            await AuditAsync(adminId, AdminActions.CreateAdmin, "Admin", admin.Id, Describe(admin));

            return new CreateAdminResponse
            {
                Admin = new AdminAccountItem { Id = admin.Id, Name = name, LastName = lastName, Email = email, CreatedAt = admin.CreatedAt },
                TemporaryPassword = temporary
            };
        }

        public async Task RemoveAdminAsync(Guid adminId, Guid targetAdminId)
        {
            if (adminId == targetAdminId)
                throw new BadRequestException("You can't remove your own admin account. Ask another admin to do it.");

            var target = await _userRepository.GetByIdAsync(targetAdminId);

            if (target == null || target.Role != UserRole.Admin || target.IsDeleted)
                throw new NotFoundException("Admin account not found");

            if (await _userRepository.CountActiveAdminsAsync() <= 1)
                throw new BadRequestException("The last admin account can't be removed.");

            // the first admin account (the oldest one) is permanent
            var main = (await _userRepository.GetActiveAdminsAsync()).FirstOrDefault();
            if (main?.Id == target.Id)
                throw new BadRequestException("The main admin account can't be removed.");

            var description = Describe(target);

            // The name stays so the audit log still shows who did what; the email is freed up and
            // the password replaced. The per-request account check logs them out right away.
            target.Email = $"deleted-{target.Id:N}@deleted.ridefixer";
            target.PasswordHash = BCrypt.Net.BCrypt.HashPassword(GenerateTemporaryPassword() + GenerateTemporaryPassword());
            target.IsDeleted = true;
            target.DeletedAt = UtcNow;
            await _userRepository.UpdateAsync(target);
            await _refreshTokenRepository.RevokeAllForUserAsync(target.Id);

            await AuditAsync(adminId, AdminActions.RemoveAdmin, "Admin", target.Id, description);
        }

        private async Task<User> GetMemberAsync(Guid userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || user.Role != UserRole.User)
                throw new NotFoundException("User not found");

            if (user.IsDeleted)
                throw new BadRequestException("This account was already deleted");

            return user;
        }

        private async Task AuditAsync(Guid adminId, string action, string targetType, Guid? targetId, string details)
        {
            await _adminRepository.AddAuditAsync(new AdminAuditLog
            {
                Id = Guid.NewGuid(),
                AdminId = adminId,
                Action = action,
                TargetType = targetType,
                TargetId = targetId,
                Details = details.Length > 500 ? details[..500] : details,
                CreatedAt = UtcNow
            });
        }

        private static string? CleanReason(string? reason)
        {
            var text = reason?.Trim();
            if (string.IsNullOrEmpty(text)) return null;
            return text.Length > MaxReasonLength ? text[..MaxReasonLength] : text;
        }

        // " Reason: ..." for messages shown to users
        private static string UserReason(string? reason)
        {
            var text = CleanReason(reason);
            return text == null ? "" : $" Reason: {text}";
        }

        // " - reason: ..." for the audit log
        private static string ReasonSuffix(string? reason)
        {
            var text = CleanReason(reason);
            return text == null ? "" : $" - reason: {text}";
        }

        private static string FullName(User? user) => user == null ? "Unknown" : $"{user.Name} {user.LastName}".Trim();

        private static string Describe(User user) => $"{FullName(user)} ({user.Email})";

        // e.g. "18 Nov 2026, 14:30" in North Macedonian time
        private static string LocalDateTime(DateTime utc) =>
            LocalTime.FromUtc(utc).ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        private static (int Page, int PageSize) Paging(int page, int pageSize)
        {
            return (Math.Max(page, 1), Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, MaxPageSize));
        }

        private static PagedResponse<T> Paged<T>(IEnumerable<T> items, int total, int page, int pageSize)
        {
            return new PagedResponse<T> { Items = items.ToList(), Total = total, Page = page, PageSize = pageSize };
        }

        private static AdminUserListItem ToListItem(AdminUserRow row)
        {
            var u = row.User;

            return new AdminUserListItem
            {
                Id = u.Id,
                Name = u.Name,
                LastName = u.LastName,
                Email = u.Email,
                Phone = u.Phone,
                ProfilePictureUrl = u.ProfilePictureUrl,
                CreatedAt = u.CreatedAt,
                IsSuspended = u.IsSuspended,
                SuspendedUntil = u.SuspendedUntil,
                IsDeleted = u.IsDeleted,
                RidesAsDriver = row.RidesAsDriver,
                RidesAsPassenger = row.RidesAsPassenger,
                AverageRating = row.AverageRating.HasValue ? Math.Round(row.AverageRating.Value, 2) : null,
                RatingCount = row.RatingCount
            };
        }

        private static AdminRatingItem ToRatingItem(AdminRatingRow row)
        {
            return new AdminRatingItem
            {
                Id = row.Rating.Id,
                RideId = row.Rating.RideId,
                FromCityName = row.FromCityName,
                ToCityName = row.ToCityName,
                FromUserId = row.Rating.FromUserId,
                FromUserName = row.FromUserName.Trim(),
                ToUserId = row.Rating.ToUserId,
                ToUserName = row.ToUserName.Trim(),
                Score = row.Rating.Score,
                Comment = row.Rating.Comment,
                CreatedAt = row.Rating.CreatedAt
            };
        }

        // readable but hard to guess; no 0/O/1/l/I to avoid mix-ups when read aloud
        private static string GenerateTemporaryPassword()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
            var chars = new char[12];
            for (var i = 0; i < chars.Length; i++)
                chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
            return new string(chars);
        }
    }
}
