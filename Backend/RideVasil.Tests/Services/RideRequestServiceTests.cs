using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for RideRequestService.RequestSeatAsync: the rules for requesting a seat on a ride.
    // Every repository is a mock, so each test decides exactly what the "database" contains.
    public class RideRequestServiceTests
    {
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly IUserBlockRepository _blocks = Substitute.For<IUserBlockRepository>();
        private readonly IWaitlistRepository _waitlist = Substitute.For<IWaitlistRepository>();
        private readonly IWaitlistService _waitlistService = Substitute.For<IWaitlistService>();
        private readonly RideRequestService _service;

        private readonly User _passenger;
        private readonly Ride _ride;

        public RideRequestServiceTests()
        {
            // the service takes IRideRequestRepository twice (requestRepository and rideRequestRepository);
            // both are the same repository, so the same mock is passed for both
            _service = new RideRequestService(
                _requests,
                _requests,
                _rides,
                _users,
                _notifications,
                _blocks,
                _waitlistService,
                _waitlist);

            // the "happy path" world: a confirmed passenger and an active ride with free seats.
            // Each test changes only the one thing it is about.
            _passenger = new User { Id = Guid.NewGuid(), Name = "Ana", LastName = "Petrova", EmailConfirmed = true };
            _ride = new Ride { Id = Guid.NewGuid(), DriverId = Guid.NewGuid(), Status = RideStatus.Active, AvailableSeats = 3 };

            _users.GetByIdAsync(_passenger.Id).Returns(_passenger);
            _rides.GetByIdAsync(_ride.Id).Returns(_ride);
            _requests.GetAcceptedPassengerIds(_ride.Id).Returns(new List<Guid>());
        }

        // every refusal: no request may be saved
        private async Task AssertRefused(string expectedMessage)
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RequestSeatAsync(_ride.Id, _passenger.Id));
            Assert.Equal(expectedMessage, ex.Message);
            await _requests.DidNotReceive().AddAsync(Arg.Any<RideRequest>());
        }

        [Fact]
        public async Task A_confirmed_passenger_can_request_a_seat_and_the_driver_is_told()
        {
            await _service.RequestSeatAsync(_ride.Id, _passenger.Id);

            // a pending request was saved for this ride and passenger
            await _requests.Received(1).AddAsync(Arg.Is<RideRequest>(r =>
                r.RideId == _ride.Id && r.PassengerId == _passenger.Id && r.Status == RideRequestStatus.Pending));

            // they leave the waiting list, if they were on it
            await _waitlist.Received(1).LeaveAsync(_ride.Id, _passenger.Id);

            // the driver (and only the driver) gets a notification
            await _notifications.Received(1).NotifyAsync(
                Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == _ride.DriverId),
                NotificationTypes.RequestReceived,
                Arg.Is<string>(text => text.Contains("Ana Petrova requested a seat")),
                "/my-rides",
                _ride.Id);
        }

        [Fact]
        public async Task An_unconfirmed_email_must_be_confirmed_first()
        {
            _passenger.EmailConfirmed = false;

            await AssertRefused(EmailConfirmation.Required);

            // it stops before even looking up the ride
            await _rides.DidNotReceive().GetByIdAsync(Arg.Any<Guid>());
        }

        [Fact]
        public async Task An_unknown_ride_says_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.RequestSeatAsync(Guid.NewGuid(), _passenger.Id));
        }

        [Theory]
        [InlineData(RideStatus.Created)]      // not published yet
        [InlineData(RideStatus.Completed)]
        [InlineData(RideStatus.Cancelled)]
        public async Task Only_active_rides_can_be_requested(RideStatus status)
        {
            _ride.Status = status;

            await AssertRefused("Ride is not active");
        }

        [Fact]
        public async Task A_driver_cant_request_their_own_ride()
        {
            _ride.DriverId = _passenger.Id;

            await AssertRefused("You cannot request your own ride");
        }

        [Fact]
        public async Task A_block_with_the_driver_or_a_passenger_stops_the_request()
        {
            _blocks.AnyBlockBetweenAsync(_passenger.Id, Arg.Any<IEnumerable<Guid>>()).Returns(true);

            // neutral message: nobody is told about blocks
            await AssertRefused("You can't request a seat on this ride");
        }

        [Fact]
        public async Task The_same_ride_cant_be_requested_twice()
        {
            _requests.GetByRideAndPassengerAsync(_ride.Id, _passenger.Id)
                .Returns(new RideRequest { RideId = _ride.Id, PassengerId = _passenger.Id });

            await AssertRefused("Ride already requested");
        }

        [Fact]
        public async Task A_full_ride_points_to_the_waiting_list()
        {
            _ride.AvailableSeats = 0;

            await AssertRefused("This ride is full. Join the waiting list instead.");
        }

        // ================================================================== accept / reject / cancel / leave
        // These use the Test Data Builder: ARide().DrivenBy(...).Active().WithSeats(...).Build()

        private readonly Guid _driverId = Guid.NewGuid();

        // stores the ride and one request on it in the mock repositories, and returns the request
        private RideRequest RequestOn(Ride ride, RideRequestStatus status)
        {
            var request = new RideRequest { Id = Guid.NewGuid(), RideId = ride.Id, PassengerId = _passenger.Id, Status = status };
            _rides.GetByIdAsync(ride.Id).Returns(ride);
            _requests.GetByIdAsync(request.Id).Returns(request);
            _requests.GetByRideAndPassengerAsync(ride.Id, _passenger.Id).Returns(request);
            _requests.GetAcceptedPassengerIds(ride.Id).Returns(new List<Guid>());
            return request;
        }

        private static IEnumerable<Guid> Only(Guid id) => Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == id);

        // ---------- accepting

        [Fact]
        public async Task The_driver_accepts_a_request_and_the_passenger_is_told()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _requests.TryAcceptAsync(request.Id, ride.Id).Returns(AcceptResult.Accepted);

            await _service.AcceptAsync(request.Id, _driverId);

            await _requests.Received(1).TryAcceptAsync(request.Id, ride.Id);
            await _notifications.Received(1).NotifyAsync(Only(_passenger.Id), NotificationTypes.RequestAccepted,
                "Marko accepted your request for Skopje → Ohrid", "/upcoming-rides", ride.Id);
        }

        [Fact]
        public async Task Only_the_driver_can_accept()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.AcceptAsync(request.Id, Guid.NewGuid()));

            Assert.Equal("Only driver can accept requests", ex.Message);
            await _requests.DidNotReceive().TryAcceptAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task An_already_processed_request_cant_be_accepted()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.AcceptAsync(request.Id, _driverId));
            Assert.Equal("Ride request already processed", ex.Message);
        }

        [Fact]
        public async Task A_full_ride_cant_accept_more_passengers()
        {
            var ride = ARide().DrivenBy(_driverId).Active().WithSeats(0).Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.AcceptAsync(request.Id, _driverId));
            Assert.Equal("No seats available", ex.Message);
        }

        [Fact]
        public async Task Two_people_who_blocked_each_other_are_never_put_in_the_same_ride()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _blocks.AnyBlockBetweenAsync(_passenger.Id, Arg.Any<IEnumerable<Guid>>()).Returns(true);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.AcceptAsync(request.Id, _driverId));

            Assert.Equal("This passenger can't join this ride", ex.Message);
            await _requests.DidNotReceive().TryAcceptAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        // The checks above give quick messages, but two accepts at the same moment can both pass them.
        // The repository's TryAcceptAsync (one database statement) is the real guard; these tests check
        // the service reacts correctly when the database says no.
        [Theory]
        [InlineData(AcceptResult.NotPending, "Ride request already processed")]
        [InlineData(AcceptResult.NoSeats, "No seats available")]
        public async Task When_two_accepts_race_the_database_decides(AcceptResult result, string expectedMessage)
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _requests.TryAcceptAsync(request.Id, ride.Id).Returns(result);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.AcceptAsync(request.Id, _driverId));

            Assert.Equal(expectedMessage, ex.Message);
            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        // ---------- rejecting

        [Fact]
        public async Task The_driver_declines_a_request_and_the_passenger_is_told()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Pending).Returns(true);

            await _service.RejectAsync(request.Id, _driverId);

            await _notifications.Received(1).NotifyAsync(Only(_passenger.Id), NotificationTypes.RequestDeclined,
                "Your request for Skopje → Ohrid was declined", "/my-requests", ride.Id);
        }

        [Fact]
        public async Task A_request_accepted_meanwhile_cant_be_declined()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Pending).Returns(false);   // the database says no

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RejectAsync(request.Id, _driverId));
            Assert.Equal("Ride request already processed", ex.Message);
        }

        [Fact]
        public async Task Only_the_driver_can_decline()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.RejectAsync(request.Id, Guid.NewGuid()));
            Assert.Equal("Only driver can reject requests", ex.Message);
        }

        // ---------- the passenger cancels or leaves

        [Fact]
        public async Task Leaving_an_accepted_seat_gives_it_back_and_tells_the_waiting_list_and_the_driver()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted).Returns(true);

            await _service.CancelByPassengerAsync(request.Id, _passenger.Id);

            await _requests.Received(1).TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted);   // gives the seat back
            await _waitlistService.Received(1).NotifySeatFreedAsync(ride.Id);
            await _notifications.Received(1).NotifyAsync(Only(_driverId), NotificationTypes.PassengerLeft,
                "Ana Petrova left your ride Skopje → Ohrid", "/my-rides", ride.Id);
        }

        [Fact]
        public async Task Cancelling_a_pending_request_tells_the_driver_but_frees_no_seat()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Pending).Returns(true);

            await _service.CancelByPassengerAsync(request.Id, _passenger.Id);

            await _waitlistService.DidNotReceive().NotifySeatFreedAsync(Arg.Any<Guid>());
            await _notifications.Received(1).NotifyAsync(Only(_driverId), NotificationTypes.RequestCancelled,
                "Ana Petrova cancelled their request for Skopje → Ohrid", "/my-rides", ride.Id);
        }

        [Fact]
        public async Task A_passenger_can_only_cancel_their_own_request()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByPassengerAsync(request.Id, Guid.NewGuid()));
            Assert.Equal("You can only cancel your own request", ex.Message);
        }

        [Fact]
        public async Task A_declined_request_cant_be_cancelled()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Rejected);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByPassengerAsync(request.Id, _passenger.Id));
            Assert.Equal("Cannot cancel rejected request", ex.Message);
        }

        [Theory]
        [InlineData(RideStatus.Completed, "Cannot cancel request for completed ride")]
        [InlineData(RideStatus.Cancelled, "Cannot cancel request for cancelled ride")]
        public async Task Requests_on_finished_rides_cant_be_cancelled(RideStatus status, string expectedMessage)
        {
            var ride = ARide().DrivenBy(_driverId).WithStatus(status).Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByPassengerAsync(request.Id, _passenger.Id));
            Assert.Equal(expectedMessage, ex.Message);
        }

        [Fact]
        public async Task Cancelling_a_request_the_driver_just_changed_asks_to_refresh()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Pending).Returns(false);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByPassengerAsync(request.Id, _passenger.Id));
            Assert.Equal("This request was just changed. Please refresh and try again.", ex.Message);
        }

        [Fact]
        public async Task Leaving_a_ride_without_a_request_says_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.LeaveRideAsync(Guid.NewGuid(), _passenger.Id));
        }

        [Fact]
        public async Task Leaving_a_ride_works_like_cancelling_the_request()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted).Returns(true);

            await _service.LeaveRideAsync(ride.Id, _passenger.Id);

            await _waitlistService.Received(1).NotifySeatFreedAsync(ride.Id);
        }

        // ---------- the driver removes a passenger

        [Fact]
        public async Task The_driver_removes_an_accepted_passenger()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted).Returns(true);

            await _service.CancelByDriverAsync(request.Id, _driverId);

            await _waitlistService.Received(1).NotifySeatFreedAsync(ride.Id);
            await _notifications.Received(1).NotifyAsync(Only(_passenger.Id), NotificationTypes.RemovedFromRide,
                "You were removed from the ride Skopje → Ohrid", "/my-requests", ride.Id);
        }

        [Fact]
        public async Task The_driver_can_only_remove_accepted_passengers()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Pending);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByDriverAsync(request.Id, _driverId));
            Assert.Equal("Only accepted requests can be cancelled by driver", ex.Message);
        }

        [Fact]
        public async Task Passengers_can_only_be_removed_from_active_rides()
        {
            var ride = ARide().DrivenBy(_driverId).Completed().Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByDriverAsync(request.Id, _driverId));
            Assert.Equal("Ride is not active", ex.Message);
        }

        [Fact]
        public async Task Removing_a_passenger_who_already_left_says_so()
        {
            var ride = ARide().DrivenBy(_driverId).Active().Build();
            var request = RequestOn(ride, RideRequestStatus.Accepted);
            _requests.TryRejectAsync(request.Id, ride.Id, RideRequestStatus.Accepted).Returns(false);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CancelByDriverAsync(request.Id, _driverId));
            Assert.Equal("This passenger already left the ride.", ex.Message);
        }
    }
}
