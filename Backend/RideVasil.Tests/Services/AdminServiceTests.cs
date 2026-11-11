using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Admin;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for AdminService: everything an admin can do.
    //
    // AdminService talks to the database only through repository INTERFACES. Here every
    // interface is replaced by a MOCK (a fake made by NSubstitute), so no database is needed:
    //   - users.GetByIdAsync(id).Returns(user)     -> "when asked for this id, answer with this user"
    //   - users.Received(1).UpdateAsync(user)       -> "check it was saved exactly once"
    //   - users.DidNotReceive().UpdateAsync(...)    -> "check nothing was saved"
    //
    // xUnit creates a NEW instance of this class for every test, so each test gets fresh mocks.
    public class AdminServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IAdminRepository _adminRepository = Substitute.For<IAdminRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly IAccountClosureService _accountClosure = Substitute.For<IAccountClosureService>();
        private readonly IWaitlistService _waitlist = Substitute.For<IWaitlistService>();
        private readonly IRealtimeNotifier _realtime = Substitute.For<IRealtimeNotifier>();
        private readonly IAccountEmailService _accountEmails = Substitute.For<IAccountEmailService>();
        private readonly AdminService _service;

        // the admin who is doing the action in each test
        private readonly Guid _currentAdminId = Guid.NewGuid();

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public AdminServiceTests()
        {
            _service = new AdminService(_adminRepository, _users, _rides, _requests, _refreshTokens, _notifications,
                _accountClosure, _waitlist, _realtime, _accountEmails, _clock);
        }

        private static User Admin(string name, Guid? id = null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            LastName = "Admin",
            Email = $"{name.ToLowerInvariant()}@ridefixer.mk",
            Role = UserRole.Admin
        };

        private User Member(string name = "Ana")
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = name,
                LastName = "Petrova",
                Email = $"{name.ToLowerInvariant()}@example.com",
                Phone = "070 123 456",
                Gender = Gender.Female,
                DateOfBirth = new DateTime(1995, 5, 20, 0, 0, 0, DateTimeKind.Utc),
                Role = UserRole.User
            };
            _users.GetByIdAsync(user.Id).Returns(user);
            return user;
        }

        private static IEnumerable<Guid> Recipients(params Guid[] expected) =>
            Arg.Is<IEnumerable<Guid>>(ids => ids.ToHashSet().SetEquals(expected));

        private Task AssertAudited(string action, string detailsContain) =>
            _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log =>
                log.Action == action && log.AdminId == _currentAdminId && log.Details.Contains(detailsContain)));

        // ================================================================== admin accounts

        [Fact]
        public async Task An_admin_cant_remove_themselves()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.RemoveAdminAsync(_currentAdminId, _currentAdminId));

            Assert.Equal("You can't remove your own admin account. Ask another admin to do it.", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Removing_an_unknown_account_says_not_found()
        {
            // no setup: an unconfigured mock returns null, like a database that finds nothing
            await Assert.ThrowsAsync<NotFoundException>(
                () => _service.RemoveAdminAsync(_currentAdminId, Guid.NewGuid()));
        }

        [Fact]
        public async Task A_normal_user_cant_be_removed_as_an_admin()
        {
            var member = Member();

            await Assert.ThrowsAsync<NotFoundException>(
                () => _service.RemoveAdminAsync(_currentAdminId, member.Id));
        }

        [Fact]
        public async Task The_last_admin_cant_be_removed()
        {
            var target = Admin("Bojana");
            _users.GetByIdAsync(target.Id).Returns(target);
            _users.CountActiveAdminsAsync().Returns(1);

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.RemoveAdminAsync(_currentAdminId, target.Id));

            Assert.Equal("The last admin account can't be removed.", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task The_main_admin_cant_be_removed()
        {
            // the main admin is the oldest one: first in the list
            var main = Admin("Main");
            var current = Admin("Current", _currentAdminId);
            _users.GetByIdAsync(main.Id).Returns(main);
            _users.CountActiveAdminsAsync().Returns(2);
            _users.GetActiveAdminsAsync().Returns(new List<User> { main, current });

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.RemoveAdminAsync(_currentAdminId, main.Id));

            Assert.Equal("The main admin account can't be removed.", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Removing_another_admin_closes_their_account_and_logs_it()
        {
            var main = Admin("Main");
            var current = Admin("Current", _currentAdminId);
            var target = Admin("Bojana");
            _users.GetByIdAsync(target.Id).Returns(target);
            _users.CountActiveAdminsAsync().Returns(3);
            _users.GetActiveAdminsAsync().Returns(new List<User> { main, current, target });

            await _service.RemoveAdminAsync(_currentAdminId, target.Id);

            // the account is closed, its email freed up, the name kept for the audit log
            Assert.True(target.IsDeleted);
            Assert.Equal(Now, target.DeletedAt);
            Assert.Equal($"deleted-{target.Id:N}@deleted.ridefixer", target.Email);
            Assert.Equal("Bojana", target.Name);

            // it was saved, the admin was logged out everywhere, and the audit log has an entry
            await _users.Received(1).UpdateAsync(target);
            await _refreshTokens.Received(1).RevokeAllForUserAsync(target.Id);
            await _adminRepository.Received(1).AddAuditAsync(Arg.Is<AdminAuditLog>(log =>
                log.Action == "RemoveAdmin" && log.TargetType == "Admin" && log.TargetId == target.Id &&
                log.Details.Contains("bojana@ridefixer.mk")));
        }

        [Fact]
        public async Task A_new_admin_gets_a_temporary_password_and_is_logged()
        {
            var response = await _service.CreateAdminAsync(_currentAdminId,
                new CreateAdminRequest { Name = "Bojana", LastName = "Petrova", Email = " Bojana@RideFixer.mk " });

            Assert.Equal(12, response.TemporaryPassword.Length);
            Assert.Equal("bojana@ridefixer.mk", response.Admin.Email);
            await _users.Received(1).AddAsync(Arg.Is<User>(u =>
                u.Role == UserRole.Admin && u.EmailConfirmed &&
                BCrypt.Net.BCrypt.Verify(response.TemporaryPassword, u.PasswordHash)));
            await AssertAudited("CreateAdmin", "bojana@ridefixer.mk");
        }

        [Fact]
        public async Task An_admin_account_never_reuses_a_normal_users_email()
        {
            var member = Member();
            _users.GetByEmailAsync(member.Email).Returns(member);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAdminAsync(_currentAdminId,
                new CreateAdminRequest { Name = "Ana", LastName = "Admin", Email = member.Email }));

            Assert.Equal("An account with this email already exists. Use a different email for the admin account.", ex.Message);
            await _users.DidNotReceive().AddAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task The_admin_list_marks_the_main_admin_and_you()
        {
            var main = Admin("Main");
            var current = Admin("Current", _currentAdminId);
            _users.GetActiveAdminsAsync().Returns(new List<User> { main, current });

            var admins = await _service.GetAdminsAsync(_currentAdminId);

            Assert.True(admins[0].IsMain);
            Assert.False(admins[0].IsYou);
            Assert.False(admins[1].IsMain);
            Assert.True(admins[1].IsYou);
        }

        // ================================================================== suspending users

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        [InlineData(366)]
        public async Task Suspension_length_must_be_1_to_365_days(int days)
        {
            var member = Member();

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.SuspendUserAsync(_currentAdminId, member.Id, "spam", days));

            Assert.Equal("Suspension length must be 1-365 days, or empty for 'until lifted'", ex.Message);
            Assert.False(member.IsSuspended);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Suspending_for_3_days_sets_the_end_date_and_logs_the_user_out()
        {
            var member = Member();

            await _service.SuspendUserAsync(_currentAdminId, member.Id, "late twice", 3);

            Assert.True(member.IsSuspended);
            Assert.Equal(Now, member.SuspendedAt);
            Assert.Equal(Now.AddDays(3), member.SuspendedUntil);     // exact, thanks to the fake clock
            await _users.Received(1).UpdateAsync(member);
            await _refreshTokens.Received(1).RevokeAllForUserAsync(member.Id);
            await AssertAudited("SuspendUser", "for 3 days (until 14 Nov 2026, 13:00) - reason: late twice");
        }

        [Fact]
        public async Task Suspending_without_days_lasts_until_lifted()
        {
            var member = Member();

            await _service.SuspendUserAsync(_currentAdminId, member.Id, null, null);

            Assert.True(member.IsSuspended);
            Assert.Null(member.SuspendedUntil);
            await AssertAudited("SuspendUser", "until lifted");
        }

        [Fact]
        public async Task An_already_suspended_user_cant_be_suspended_again()
        {
            var member = Member();
            member.IsSuspended = true;

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.SuspendUserAsync(_currentAdminId, member.Id, null, 3));

            Assert.Equal("User is already suspended", ex.Message);
        }

        [Fact]
        public async Task Admin_accounts_cant_be_suspended()
        {
            var otherAdmin = Admin("Marko");
            _users.GetByIdAsync(otherAdmin.Id).Returns(otherAdmin);

            await Assert.ThrowsAsync<NotFoundException>(
                () => _service.SuspendUserAsync(_currentAdminId, otherAdmin.Id, null, 3));
        }

        [Fact]
        public async Task A_deleted_account_cant_be_changed()
        {
            var member = Member();
            member.IsDeleted = true;

            var ex = await Assert.ThrowsAsync<BadRequestException>(
                () => _service.SuspendUserAsync(_currentAdminId, member.Id, null, 3));
            Assert.Equal("This account was already deleted", ex.Message);
        }

        [Fact]
        public async Task Unsuspending_clears_the_suspension()
        {
            var member = Member();
            member.IsSuspended = true;
            member.SuspendedAt = Now.AddDays(-1);
            member.SuspendedUntil = Now.AddDays(2);

            await _service.UnsuspendUserAsync(_currentAdminId, member.Id);

            Assert.False(member.IsSuspended);
            Assert.Null(member.SuspendedAt);
            Assert.Null(member.SuspendedUntil);
            await AssertAudited("UnsuspendUser", member.Email);
        }

        [Fact]
        public async Task A_user_who_isnt_suspended_cant_be_unsuspended()
        {
            var member = Member();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UnsuspendUserAsync(_currentAdminId, member.Id));
            Assert.Equal("User is not suspended", ex.Message);
        }

        [Fact]
        public async Task Ended_suspensions_are_lifted_and_logged_under_the_admin_who_suspended()
        {
            var member = Member();
            member.IsSuspended = true;
            member.SuspendedUntil = Now.AddMinutes(-1);
            _adminRepository.GetExpiredSuspensionsAsync(Now).Returns(new List<User> { member });
            _adminRepository.GetLastActingAdminAsync("SuspendUser", member.Id).Returns(_currentAdminId);

            var lifted = await _service.LiftExpiredSuspensionsAsync();

            Assert.Equal(1, lifted);
            Assert.False(member.IsSuspended);
            await _notifications.Received(1).NotifyAsync(Recipients(member.Id), NotificationTypes.AccountReactivated,
                "Your suspension has ended. Your account is active again.", "/", null);
            await AssertAudited("SuspensionEnded", "ended automatically");
        }

        [Fact]
        public async Task Without_a_known_suspending_admin_the_lift_is_not_logged()
        {
            var member = Member();
            member.IsSuspended = true;
            _adminRepository.GetExpiredSuspensionsAsync(Now).Returns(new List<User> { member });

            await _service.LiftExpiredSuspensionsAsync();

            Assert.False(member.IsSuspended);
            await _adminRepository.DidNotReceive().AddAuditAsync(Arg.Any<AdminAuditLog>());
        }

        // ================================================================== users: edit, reset, delete

        [Fact]
        public async Task Editing_a_user_saves_the_changes_and_logs_old_and_new_values()
        {
            var member = Member();

            await _service.UpdateUserAsync(_currentAdminId, member.Id, new UpdateUserRequest
            {
                Name = "Marija", LastName = "Petrova", Phone = "071 999 888",
                Gender = Gender.Female, DateOfBirth = new DateTime(1995, 5, 20)
            });

            Assert.Equal("Marija", member.Name);
            Assert.Equal("071 999 888", member.Phone);
            await _users.Received(1).UpdateAsync(member);
            await AssertAudited("EditUser", "first name: Ana -> Marija; phone: 070 123 456 -> 071 999 888");
        }

        [Fact]
        public async Task Saving_without_changes_says_so()
        {
            var member = Member();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateUserAsync(_currentAdminId, member.Id,
                new UpdateUserRequest { Name = "Ana", LastName = "Petrova", Phone = "070 123 456", Gender = Gender.Female, DateOfBirth = new DateTime(1995, 5, 20) }));

            Assert.Equal("Nothing was changed", ex.Message);
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>());
        }

        [Fact]
        public async Task Edited_details_follow_the_registration_rules()
        {
            var member = Member();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateUserAsync(_currentAdminId, member.Id,
                new UpdateUserRequest { Name = "A", LastName = "Petrova", Phone = "070 123 456", Gender = Gender.Female, DateOfBirth = new DateTime(1995, 5, 20) }));

            Assert.Equal("First name must be 2-50 characters", ex.Message);
        }

        [Fact]
        public async Task Resetting_a_password_gives_a_temporary_one_and_logs_the_user_out()
        {
            var member = Member();

            var response = await _service.ResetPasswordAsync(_currentAdminId, member.Id);

            Assert.Equal(12, response.TemporaryPassword.Length);
            Assert.True(BCrypt.Net.BCrypt.Verify(response.TemporaryPassword, member.PasswordHash));
            await _refreshTokens.Received(1).RevokeAllForUserAsync(member.Id);
            await AssertAudited("ResetPassword", member.Email);
        }

        [Fact]
        public async Task Deleting_a_user_uses_the_account_closure_steps_and_logs_the_reason()
        {
            var member = Member();
            _accountClosure.CloseAccountAsync(member).Returns("/uploads/ana.jpg");

            var oldPicture = await _service.DeleteUserAsync(_currentAdminId, member.Id, "  asked to be removed  ");

            Assert.Equal("/uploads/ana.jpg", oldPicture);      // so the controller can delete the photo file
            await _accountClosure.Received(1).CloseAccountAsync(member);
            await AssertAudited("DeleteUser", "ana@example.com (ana@example.com) - reason: asked to be removed".Replace("ana@example.com (", "Ana Petrova ("));
        }

        // ================================================================== messages and announcements

        [Fact]
        public async Task A_message_reaches_the_users_bell_and_email_and_is_logged()
        {
            var member = Member();

            await _service.SendUserMessageAsync(_currentAdminId, member.Id,
                new UserMessageRequest { Message = "  Please be on time.  ", Link = "/help-safety" });

            await _notifications.Received(1).NotifyAsync(Recipients(member.Id), NotificationTypes.AdminMessage,
                "Message from Ride Fixer: Please be on time.", "/help-safety", null);
            await _accountEmails.Received(1).SendAdminMessageAsync(member, "Please be on time.", "/help-safety");
            await AssertAudited("MessageUser", ": Please be on time.");
        }

        [Theory]
        [InlineData("   ", null, "Message text is required")]
        [InlineData(null, "https://evil.example", "Link must be a page of the app, e.g. /help-safety")]
        [InlineData(null, "//evil.example", "Link must be a page of the app, e.g. /help-safety")]
        public async Task Bad_messages_are_refused(string? text, string? link, string expected)
        {
            var member = Member();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.SendUserMessageAsync(_currentAdminId, member.Id,
                new UserMessageRequest { Message = text ?? "Hello", Link = link }));

            Assert.Equal(expected, ex.Message);
            await _accountEmails.DidNotReceive().SendAdminMessageAsync(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<string?>());
        }

        [Fact]
        public async Task A_message_can_be_at_most_250_characters()
        {
            var member = Member();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.SendUserMessageAsync(_currentAdminId, member.Id,
                new UserMessageRequest { Message = new string('x', 251) }));
            Assert.Equal("Message can be at most 250 characters", ex.Message);
        }

        [Fact]
        public async Task An_announcement_goes_to_every_active_user_and_is_logged()
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            _adminRepository.GetActiveUserIdsAsync().Returns(new List<Guid> { a, b });

            var response = await _service.SendAnnouncementAsync(_currentAdminId,
                new AnnouncementRequest { Message = "Ride Fixer is offline on Sunday 02:00-03:00." });

            Assert.Equal(2, response.Recipients);
            await _notifications.Received(1).NotifyAsync(Recipients(a, b), NotificationTypes.Announcement,
                "Ride Fixer: Ride Fixer is offline on Sunday 02:00-03:00.", null, null);
            await AssertAudited("Announcement", "2 recipients:");
        }

        [Fact]
        public async Task Empty_or_too_long_announcements_are_refused()
        {
            Assert.Equal("Announcement text is required",
                (await Assert.ThrowsAsync<BadRequestException>(() => _service.SendAnnouncementAsync(_currentAdminId, new AnnouncementRequest { Message = "  " }))).Message);
            Assert.Equal("Announcement can be at most 250 characters",
                (await Assert.ThrowsAsync<BadRequestException>(() => _service.SendAnnouncementAsync(_currentAdminId, new AnnouncementRequest { Message = new string('x', 251) }))).Message);
        }

        // ================================================================== rides

        private Ride StoredRide(Ride ride)
        {
            _rides.GetByIdAsync(ride.Id).Returns(ride);
            _requests.GetByRideIdAsync(ride.Id).Returns(ride.RideRequests.ToList());
            _requests.GetAcceptedPassengerIds(ride.Id).Returns(ride.RideRequests
                .Where(r => r.Status == RideRequestStatus.Accepted).Select(r => r.PassengerId).ToList());
            return ride;
        }

        [Fact]
        public async Task Cancelling_a_ride_tells_passengers_the_driver_and_the_waiting_list()
        {
            var ana = Guid.NewGuid();
            var bojan = Guid.NewGuid();
            var ride = StoredRide(ARide().Active().WithAcceptedPassenger(ana).WithPendingRequest(bojan).WithRejectedRequest(Guid.NewGuid()).Build());
            _rides.TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Cancelled).Returns(true);

            await _service.CancelRideAsync(_currentAdminId, ride.Id, "unsafe driving");

            const string message = "The ride Skopje → Ohrid was cancelled by Ride Fixer support. Reason: unsafe driving";
            await _notifications.Received(1).NotifyAsync(Recipients(ana, bojan), NotificationTypes.RideCancelled, message, "/", ride.Id);
            await _notifications.Received(1).NotifyAsync(Recipients(ride.DriverId), NotificationTypes.RideCancelled, message, "/my-rides", ride.Id);
            await _waitlist.Received(1).NotifyRideCancelledAsync(ride, false);
            await AssertAudited("CancelRide", "Skopje → Ohrid");
        }

        [Fact]
        public async Task A_finished_ride_cant_be_cancelled_by_an_admin()
        {
            var ride = StoredRide(ARide().Completed().Build());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelRideAsync(_currentAdminId, ride.Id, null));
            Assert.Equal("Only rides that haven't finished can be cancelled", ex.Message);
        }

        [Fact]
        public async Task A_ride_changed_meanwhile_asks_to_refresh()
        {
            var ride = StoredRide(ARide().Active().Build());
            _rides.TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Cancelled).Returns(false);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelRideAsync(_currentAdminId, ride.Id, null));

            Assert.Equal("The ride was just changed. Please refresh and try again.", ex.Message);
            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        [Fact]
        public async Task Deleting_an_upcoming_ride_tells_everyone_without_linking_to_the_deleted_ride()
        {
            var ana = Guid.NewGuid();
            var ride = StoredRide(ARide().Active().WithAcceptedPassenger(ana).Build());

            await _service.DeleteRideAsync(_currentAdminId, ride.Id, null);

            // rideId null: the notification must survive the ride being deleted
            await _notifications.Received(1).NotifyAsync(Recipients(ana, ride.DriverId), NotificationTypes.RideCancelled,
                "The ride Skopje → Ohrid was removed by Ride Fixer support.", "/", null);
            await _waitlist.Received(1).NotifyRideCancelledAsync(ride, true);
            await _adminRepository.Received(1).DeleteRideAsync(ride.Id);
            await AssertAudited("DeleteRide", "Skopje → Ohrid");
        }

        [Fact]
        public async Task Deleting_a_finished_ride_tells_nobody()
        {
            var ride = StoredRide(ARide().Completed().WithAcceptedPassenger(Guid.NewGuid()).Build());

            await _service.DeleteRideAsync(_currentAdminId, ride.Id, null);

            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
            await _adminRepository.Received(1).DeleteRideAsync(ride.Id);
        }

        private (Ride Ride, RideRequest Request, User Passenger) RideWithRequest(RideRequestStatus status)
        {
            var passenger = Member();
            var ride = StoredRide(ARide().Active().WithRequest(passenger.Id, status).Build());
            var request = ride.RideRequests.Single();
            _requests.GetByIdAsync(request.Id).Returns(request);
            return (ride, request, passenger);
        }

        [Fact]
        public async Task Removing_an_accepted_passenger_tells_them_and_the_driver_and_frees_the_seat()
        {
            var (ride, request, passenger) = RideWithRequest(RideRequestStatus.Accepted);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted).Returns(true);

            await _service.RemovePassengerAsync(_currentAdminId, ride.Id, request.Id, null);

            await _notifications.Received(1).NotifyAsync(Recipients(passenger.Id), NotificationTypes.RemovedFromRide,
                "You were removed from the ride Skopje → Ohrid by Ride Fixer support.", "/my-requests", ride.Id);
            await _notifications.Received(1).NotifyAsync(Recipients(ride.DriverId), NotificationTypes.PassengerLeft,
                "Ride Fixer support removed Ana Petrova from your ride Skopje → Ohrid", "/my-rides", ride.Id);
            await _waitlist.Received(1).NotifySeatFreedAsync(ride.Id);
            await AssertAudited("RemovePassenger", "Ana Petrova removed from Skopje → Ohrid");
        }

        [Fact]
        public async Task Removing_a_pending_request_only_tells_the_passenger()
        {
            var (ride, request, _) = RideWithRequest(RideRequestStatus.Pending);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Pending).Returns(true);

            await _service.RemovePassengerAsync(_currentAdminId, ride.Id, request.Id, null);

            await _notifications.Received(1).NotifyAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Guid?>());
            await _waitlist.DidNotReceive().NotifySeatFreedAsync(Arg.Any<Guid>());
        }

        [Fact]
        public async Task Removing_a_passenger_checks_the_request_belongs_to_the_ride()
        {
            var (_, request, _) = RideWithRequest(RideRequestStatus.Accepted);

            await Assert.ThrowsAsync<NotFoundException>(() => _service.RemovePassengerAsync(_currentAdminId, Guid.NewGuid(), request.Id, null));
        }

        [Fact]
        public async Task A_declined_passenger_isnt_on_the_ride()
        {
            var (ride, request, _) = RideWithRequest(RideRequestStatus.Rejected);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RemovePassengerAsync(_currentAdminId, ride.Id, request.Id, null));
            Assert.Equal("This passenger is not on the ride", ex.Message);
        }

        [Fact]
        public async Task Removing_a_passenger_changed_meanwhile_asks_to_refresh()
        {
            var (ride, request, _) = RideWithRequest(RideRequestStatus.Accepted);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted).Returns(false);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RemovePassengerAsync(_currentAdminId, ride.Id, request.Id, null));
            Assert.Equal("The request was just changed. Please refresh and try again.", ex.Message);
        }

        // ================================================================== chat messages and reviews

        private RideMessage StoredMessage(Ride ride, string text)
        {
            var sender = new User { Id = Guid.NewGuid(), Name = "Marko", LastName = "Stojanov" };
            var message = new RideMessage { Id = Guid.NewGuid(), RideId = ride.Id, SenderId = sender.Id, Sender = sender, Text = text };
            _adminRepository.GetMessageAsync(message.Id).Returns(message);
            return message;
        }

        [Fact]
        public async Task Deleting_a_chat_message_removes_it_live_from_everyones_chat()
        {
            var ana = Guid.NewGuid();
            var ride = StoredRide(ARide().Active().WithAcceptedPassenger(ana).Build());
            var message = StoredMessage(ride, "Send me your phone number");

            await _service.DeleteMessageAsync(_currentAdminId, message.Id);

            await _adminRepository.Received(1).DeleteMessageAsync(message.Id);
            await _realtime.Received(1).MessageDeletedAsync(Recipients(ana, ride.DriverId), ride.Id, message.Id);
            await AssertAudited("DeleteMessage", "by Marko Stojanov in ride");
        }

        [Fact]
        public async Task A_long_deleted_message_is_shortened_in_the_audit_log()
        {
            var ride = StoredRide(ARide().Active().Build());
            var message = StoredMessage(ride, new string('a', 200));

            await _service.DeleteMessageAsync(_currentAdminId, message.Id);

            await AssertAudited("DeleteMessage", "\"" + new string('a', 120) + "…\"");
        }

        [Fact]
        public async Task A_failed_live_update_doesnt_stop_the_delete()
        {
            var ride = StoredRide(ARide().Active().Build());
            var message = StoredMessage(ride, "spam");
            _realtime.MessageDeletedAsync(default!, default, default).ThrowsAsyncForAnyArgs(new Exception("hub down"));

            await _service.DeleteMessageAsync(_currentAdminId, message.Id);   // no exception

            await AssertAudited("DeleteMessage", "spam");
        }

        [Fact]
        public async Task Deleting_an_unknown_message_says_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteMessageAsync(_currentAdminId, Guid.NewGuid()));
        }

        [Fact]
        public async Task Deleting_a_review_is_logged_with_its_text()
        {
            var ratingId = Guid.NewGuid();
            _adminRepository.GetRatingRowAsync(ratingId).Returns(new AdminRatingRow
            {
                Rating = new Rating { Id = ratingId, Score = 1, Comment = "Rude driver" },
                FromUserName = "Ana Petrova",
                ToUserName = "Marko Stojanov"
            });
            _adminRepository.DeleteRatingAsync(ratingId).Returns(true);

            await _service.DeleteRatingAsync(_currentAdminId, ratingId);

            await AssertAudited("DeleteRating", "1★ from Ana Petrova to Marko Stojanov: \"Rude driver\"");
        }

        [Fact]
        public async Task Deleting_an_unknown_review_says_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteRatingAsync(_currentAdminId, Guid.NewGuid()));
            await _adminRepository.DidNotReceive().AddAuditAsync(Arg.Any<AdminAuditLog>());
        }

        // ================================================================== lists and statistics

        [Fact]
        public async Task Statistics_fill_in_missing_ride_statuses_and_round_the_average()
        {
            _adminRepository.GetStatsAsync().Returns(new AdminStats
            {
                Users = 31,
                RidesByStatus = new Dictionary<RideStatus, int> { [RideStatus.Active] = 3, [RideStatus.Completed] = 13 },
                AverageRating = 3.5714,
                OpenReports = 2
            });

            var stats = await _service.GetStatsAsync();

            Assert.Equal(31, stats.Users);
            Assert.Equal(3, stats.ActiveRides);
            Assert.Equal(13, stats.CompletedRides);
            Assert.Equal(0, stats.CancelledRides);         // not in the dictionary -> 0
            Assert.Equal(0, stats.CreatedRides);
            Assert.Equal(3.57, stats.AverageRating);
            Assert.Equal(2, stats.OpenReports);
        }

        [Fact]
        public async Task Statistics_without_ratings_have_no_average()
        {
            _adminRepository.GetStatsAsync().Returns(new AdminStats { AverageRating = null });

            Assert.Null((await _service.GetStatsAsync()).AverageRating);
        }

        [Theory]
        [InlineData(0, 0, 1, 20)]        // no paging given: page 1, 20 per page
        [InlineData(-5, 500, 1, 100)]    // nonsense values are clamped (max 100 per page)
        [InlineData(3, 50, 3, 50)]
        public async Task Lists_page_sensibly(int page, int pageSize, int expectedPage, int expectedSize)
        {
            _adminRepository.SearchUsersAsync(default, default, default, default).ReturnsForAnyArgs((new List<AdminUserRow>(), 0));

            var result = await _service.GetUsersAsync(null, "Suspended", page, pageSize);

            Assert.Equal(expectedPage, result.Page);
            Assert.Equal(expectedSize, result.PageSize);
            // the status filter is passed in lowercase
            await _adminRepository.Received(1).SearchUsersAsync(null, "suspended", expectedPage, expectedSize);
        }

        [Fact]
        public async Task The_user_list_maps_each_row_and_rounds_the_rating()
        {
            var member = Member();
            _adminRepository.SearchUsersAsync(default, default, default, default).ReturnsForAnyArgs(
                (new List<AdminUserRow> { new() { User = member, RidesAsDriver = 4, RidesAsPassenger = 2, AverageRating = 4.6666, RatingCount = 3 } }, 31));

            var result = await _service.GetUsersAsync("ana", null, 1, 20);

            Assert.Equal(31, result.Total);
            var item = Assert.Single(result.Items);
            Assert.Equal("ana@example.com", item.Email);
            Assert.Equal(4, item.RidesAsDriver);
            Assert.Equal(4.67, item.AverageRating);
        }

        [Fact]
        public async Task A_users_detail_page_counts_passengers_on_their_rides()
        {
            var member = Member();
            var driven = ARide().DrivenBy(member.Id).Active().WithAcceptedPassenger(Guid.NewGuid()).WithAcceptedPassenger(Guid.NewGuid()).WithPendingRequest(Guid.NewGuid()).Build();
            _adminRepository.GetUserRowAsync(member.Id).Returns(new AdminUserRow { User = member });
            _adminRepository.GetRidesByDriverAsync(member.Id).Returns(new List<Ride> { driven });
            _adminRepository.GetRequestsByPassengerAsync(member.Id).Returns(new List<RideRequest>());
            _adminRepository.GetRatingsForUserAsync(member.Id, Arg.Any<bool>()).Returns(new List<AdminRatingRow>());

            var detail = await _service.GetUserAsync(member.Id);

            var ride = Assert.Single(detail.DrivenRides);
            Assert.Equal(2, ride.AcceptedCount);
            Assert.Equal(1, ride.PendingCount);
            Assert.Equal("Ana Petrova", ride.DriverName);
            Assert.Equal(Gender.Female, detail.Gender);
        }

        [Fact]
        public async Task Admin_accounts_have_no_user_detail_page()
        {
            var admin = Admin("Marko");
            _adminRepository.GetUserRowAsync(admin.Id).Returns(new AdminUserRow { User = admin });

            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetUserAsync(admin.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetUserAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task The_ride_list_shows_the_counts_from_the_database()
        {
            var ride = ARide().Active().WithDriverNamed("Elena", "Stojanova").Build();
            _adminRepository.SearchRidesAsync(default, default, default, default).ReturnsForAnyArgs(
                (new List<AdminRideRow> { new() { Ride = ride, AcceptedCount = 2, PendingCount = 1, MessageCount = 7 } }, 1));

            var item = Assert.Single((await _service.GetRidesAsync(null, RideStatus.Active, 1, 20)).Items);

            Assert.Equal("Skopje", item.FromCityName);
            Assert.Equal("Elena Stojanova", item.DriverName);
            Assert.Equal(7, item.MessageCount);
        }

        [Fact]
        public async Task A_rides_detail_lists_requests_and_messages_oldest_first()
        {
            var ana = new User { Id = Guid.NewGuid(), Name = "Ana", LastName = "Petrova" };
            var ride = ARide().Active().WithDriverNamed("Elena", "Stojanova")
                .WithMessage(ana, "second", Now)
                .WithMessage(ana, "first", Now.AddMinutes(-5))
                .WithOfflinePassenger("Dimitar", "Iliev")
                .Build();
            ride.RideRequests.Add(new RideRequest { Id = Guid.NewGuid(), PassengerId = Guid.NewGuid(), Status = RideRequestStatus.Pending, CreatedAt = Now });
            ride.RideRequests.Add(new RideRequest { Id = Guid.NewGuid(), PassengerId = ana.Id, Passenger = ana, Status = RideRequestStatus.Accepted, CreatedAt = Now.AddHours(-1) });
            _adminRepository.GetRideDetailAsync(ride.Id).Returns(ride);
            _adminRepository.GetRatingsForRideAsync(ride.Id).Returns(new List<AdminRatingRow>());

            var detail = await _service.GetRideAsync(ride.Id);

            Assert.Equal(new[] { "first", "second" }, detail.Messages.Select(m => m.Text));
            Assert.Equal("Ana Petrova", detail.Requests[0].PassengerName);   // the older request first
            Assert.Equal(1, detail.AcceptedCount);
            Assert.Equal(1, detail.PendingCount);
            Assert.Equal(2, detail.MessageCount);
            Assert.Equal("Dimitar Iliev", Assert.Single(detail.ExternalPassengers));
        }

        [Fact]
        public async Task An_unknown_rides_detail_says_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetRideAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task Review_and_audit_lists_trim_the_names()
        {
            _adminRepository.SearchRatingsAsync(default, default, default).ReturnsForAnyArgs((new List<AdminRatingRow>
            {
                new() { Rating = new Rating { Score = 5 }, FromUserName = " Ana Petrova ", ToUserName = "Marko Stojanov " }
            }, 1));
            _adminRepository.GetAuditLogAsync(default, default).ReturnsForAnyArgs((new List<AdminAuditRow>
            {
                new() { Log = new AdminAuditLog { Action = "SuspendUser", Details = "x" }, AdminName = " Ride Fixer Admin " }
            }, 1));

            var review = Assert.Single((await _service.GetRatingsAsync(null, 1, 20)).Items);
            var entry = Assert.Single((await _service.GetAuditLogAsync(1, 30)).Items);

            Assert.Equal("Ana Petrova", review.FromUserName);
            Assert.Equal("Marko Stojanov", review.ToUserName);
            Assert.Equal("Ride Fixer Admin", entry.AdminName);
        }
    }
}
