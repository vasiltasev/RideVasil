using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;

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
                Substitute.For<IWaitlistService>(),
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
    }
}
