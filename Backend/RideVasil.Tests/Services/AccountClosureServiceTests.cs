using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for AccountClosureService: what happens when an account is closed
    // (by the user themselves or by an admin).
    public class AccountClosureServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IAdminRepository _adminRepository = Substitute.For<IAdminRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly IWaitlistService _waitlist = Substitute.For<IWaitlistService>();
        private readonly AccountClosureService _service;

        private readonly User _user = new()
        {
            Id = Guid.NewGuid(),
            Name = "Ana",
            LastName = "Petrova",
            Email = "ana@example.com",
            Phone = "070 123 456",
            ProfilePictureUrl = "/uploads/ana.jpg",
            PasswordHash = "old-hash",
            IsSuspended = true,
            SuspendedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        public AccountClosureServiceTests()
        {
            _service = new AccountClosureService(_adminRepository, _users, _rides, _requests, _notifications, _waitlist, _clock);

            // no rides unless a test adds some
            _adminRepository.GetRidesByDriverAsync(_user.Id).Returns(new List<Ride>());
            _adminRepository.GetRequestsByPassengerAsync(_user.Id).Returns(new List<RideRequest>());
        }

        private static IEnumerable<Guid> Recipients(params Guid[] expected) =>
            Arg.Is<IEnumerable<Guid>>(ids => ids.ToHashSet().SetEquals(expected));

        // ------------------------------------------------------------------ personal data

        [Fact]
        public async Task Personal_data_is_removed_and_the_old_picture_returned()
        {
            var oldPicture = await _service.CloseAccountAsync(_user);

            Assert.Equal("/uploads/ana.jpg", oldPicture);    // so the caller can delete the file
            Assert.Equal("Deleted", _user.Name);
            Assert.Equal("user", _user.LastName);
            Assert.Equal($"deleted-{_user.Id:N}@deleted.ridefixer", _user.Email);
            Assert.Equal("", _user.Phone);
            Assert.Null(_user.ProfilePictureUrl);
            Assert.NotEqual("old-hash", _user.PasswordHash);   // nobody can log in with the old password
            Assert.True(_user.IsDeleted);
            Assert.Equal(_clock.GetUtcNow().UtcDateTime, _user.DeletedAt);
            Assert.False(_user.IsSuspended);
            Assert.Null(_user.SuspendedAt);

            await _users.Received(1).UpdateAsync(_user);
            await _adminRepository.Received(1).DeletePersonalDataAsync(_user.Id);
        }

        // ------------------------------------------------------------------ rides they drive

        [Fact]
        public async Task Upcoming_rides_they_drive_are_cancelled_and_passengers_told()
        {
            var accepted = Guid.NewGuid();
            var pending = Guid.NewGuid();
            var ride = ARide().DrivenBy(_user.Id).Active().WithAcceptedPassenger(accepted).WithPendingRequest(pending).WithRejectedRequest(Guid.NewGuid()).Build();
            _adminRepository.GetRidesByDriverAsync(_user.Id).Returns(new List<Ride> { ride });
            _rides.TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Cancelled).Returns(true);

            await _service.CloseAccountAsync(_user);

            await _notifications.Received(1).NotifyAsync(Recipients(accepted, pending), NotificationTypes.RideCancelled,
                "The ride Skopje → Ohrid was cancelled because the driver's account was closed", "/", ride.Id);
            await _waitlist.Received(1).NotifyRideCancelledAsync(ride);
        }

        [Fact]
        public async Task Finished_rides_they_drove_are_left_alone()
        {
            var ride = ARide().DrivenBy(_user.Id).Completed().WithAcceptedPassenger(Guid.NewGuid()).Build();
            _adminRepository.GetRidesByDriverAsync(_user.Id).Returns(new List<Ride> { ride });

            await _service.CloseAccountAsync(_user);

            await _rides.DidNotReceive().TryChangeStatusAsync(Arg.Any<Guid>(), Arg.Any<RideStatus>(), Arg.Any<RideStatus>());
            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        [Fact]
        public async Task A_ride_that_changed_meanwhile_is_skipped()
        {
            var ride = ARide().DrivenBy(_user.Id).Active().WithAcceptedPassenger(Guid.NewGuid()).Build();
            _adminRepository.GetRidesByDriverAsync(_user.Id).Returns(new List<Ride> { ride });
            _rides.TryChangeStatusAsync(ride.Id, RideStatus.Active, RideStatus.Cancelled).Returns(false);

            await _service.CloseAccountAsync(_user);

            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
            await _users.Received(1).UpdateAsync(_user);    // the account is still closed
        }

        // ------------------------------------------------------------------ rides they joined

        private RideRequest JoinedRequest(RideRequestStatus status, RideStatus rideStatus = RideStatus.Active)
        {
            var ride = ARide().WithStatus(rideStatus).Build();
            var request = new RideRequest { Id = Guid.NewGuid(), RideId = ride.Id, Ride = ride, PassengerId = _user.Id, Status = status };
            _adminRepository.GetRequestsByPassengerAsync(_user.Id).Returns(new List<RideRequest> { request });
            _requests.TryRejectAsync(request.Id, ride.Id, status).Returns(true);
            return request;
        }

        [Fact]
        public async Task Leaving_an_accepted_seat_tells_the_driver_and_the_waiting_list()
        {
            var request = JoinedRequest(RideRequestStatus.Accepted);

            await _service.CloseAccountAsync(_user);

            await _requests.Received(1).TryRejectAsync(request.Id, request.RideId, RideRequestStatus.Accepted);
            await _notifications.Received(1).NotifyAsync(Recipients(request.Ride.DriverId), NotificationTypes.PassengerLeft,
                "A passenger left your ride Skopje → Ohrid (their account was closed)", "/my-rides", request.RideId);
            await _waitlist.Received(1).NotifySeatFreedAsync(request.RideId);
        }

        [Fact]
        public async Task A_pending_request_is_withdrawn_quietly()
        {
            var request = JoinedRequest(RideRequestStatus.Pending);

            await _service.CloseAccountAsync(_user);

            await _requests.Received(1).TryRejectAsync(request.Id, request.RideId, RideRequestStatus.Pending);
            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
            await _waitlist.DidNotReceive().NotifySeatFreedAsync(Arg.Any<Guid>());
        }

        [Theory]
        [InlineData(RideRequestStatus.Rejected, RideStatus.Active)]
        [InlineData(RideRequestStatus.Accepted, RideStatus.Completed)]
        [InlineData(RideRequestStatus.Accepted, RideStatus.Cancelled)]
        public async Task Declined_requests_and_past_rides_are_left_alone(RideRequestStatus status, RideStatus rideStatus)
        {
            JoinedRequest(status, rideStatus);

            await _service.CloseAccountAsync(_user);

            await _requests.DidNotReceive().TryRejectAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<RideRequestStatus>());
        }
    }
}
