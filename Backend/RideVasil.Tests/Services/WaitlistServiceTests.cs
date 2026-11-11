using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for WaitlistService: waiting for a seat on a full ride, and telling the
    // people waiting when a seat opens up or the ride is cancelled.
    public class WaitlistServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IWaitlistRepository _waitlist = Substitute.For<IWaitlistRepository>();
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IUserBlockRepository _blocks = Substitute.For<IUserBlockRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly WaitlistService _service;

        private readonly Guid _me = Guid.NewGuid();

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public WaitlistServiceTests()
        {
            _service = new WaitlistService(_waitlist, _rides, _requests, _blocks, _notifications, _users, _clock);

            // I have a confirmed email unless a test says otherwise
            _users.GetByIdAsync(_me).Returns(new User { Id = _me, EmailConfirmed = true });
        }

        // a full, active ride on Saturday 14 Nov at 13:00 UTC (14:00 in North Macedonia)
        private Ride StoredRide(Func<Builders.RideBuilder, Builders.RideBuilder>? change = null)
        {
            var builder = ARide().Active().WithSeats(0).Departing(new DateTime(2026, 11, 14, 13, 0, 0, DateTimeKind.Utc));
            var ride = (change?.Invoke(builder) ?? builder).Build();
            _rides.GetByIdAsync(ride.Id).Returns(ride);
            _requests.GetAcceptedPassengerIds(ride.Id).Returns(new List<Guid>());
            return ride;
        }

        // ------------------------------------------------------------------ joining

        [Fact]
        public async Task Joining_a_full_ride_returns_my_place_in_line()
        {
            var ride = StoredRide();
            _waitlist.GetPositionAsync(ride.Id, _me).Returns(3);

            var response = await _service.JoinAsync(_me, ride.Id);

            Assert.Equal(3, response.Position);
            await _waitlist.Received(1).JoinAsync(ride.Id, _me);
        }

        [Fact]
        public async Task An_unconfirmed_email_cant_join()
        {
            _users.GetByIdAsync(_me).Returns(new User { Id = _me, EmailConfirmed = false });

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, StoredRide().Id));
            Assert.Equal(EmailConfirmation.Required, ex.Message);
        }

        [Fact]
        public async Task An_unknown_ride_says_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.JoinAsync(_me, Guid.NewGuid()));
            Assert.Equal("Ride not found", ex.Message);
        }

        [Fact]
        public async Task A_ride_that_isnt_active_cant_be_joined()
        {
            var ride = StoredRide(b => b.Created());

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, ride.Id));
            Assert.Equal("This ride is no longer available", ex.Message);
        }

        [Fact]
        public async Task A_ride_that_already_left_cant_be_joined()
        {
            var ride = StoredRide(b => b.Departing(Now.AddMinutes(-1)));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, ride.Id));
            Assert.Equal("This ride is no longer available", ex.Message);
        }

        [Fact]
        public async Task A_driver_cant_wait_for_their_own_ride()
        {
            var ride = StoredRide(b => b.DrivenBy(_me));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, ride.Id));
            Assert.Equal("You can't join the waiting list of your own ride", ex.Message);
        }

        [Fact]
        public async Task Someone_who_already_requested_cant_also_wait()
        {
            var ride = StoredRide();
            _requests.GetByRideAndPassengerAsync(ride.Id, _me).Returns(new RideRequest { PassengerId = _me });

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, ride.Id));
            Assert.Equal("You already requested this ride", ex.Message);
        }

        [Fact]
        public async Task A_ride_with_free_seats_needs_a_request_not_a_waiting_list()
        {
            var ride = StoredRide(b => b.WithSeats(1));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, ride.Id));
            Assert.Equal("This ride has free seats. Request a seat instead.", ex.Message);
        }

        [Fact]
        public async Task A_block_with_someone_on_the_ride_stops_joining()
        {
            var ride = StoredRide();
            _blocks.AnyBlockBetweenAsync(_me, Arg.Any<IEnumerable<Guid>>()).Returns(true);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.JoinAsync(_me, ride.Id));

            Assert.Equal("You can't join the waiting list for this ride", ex.Message);
            await _waitlist.DidNotReceive().JoinAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task Leaving_a_list_im_not_on_says_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.LeaveAsync(_me, Guid.NewGuid()));
            Assert.Equal("You are not on the waiting list for this ride", ex.Message);
        }

        [Fact]
        public async Task Leaving_works_when_im_on_the_list()
        {
            var rideId = Guid.NewGuid();
            _waitlist.LeaveAsync(rideId, _me).Returns(true);

            await _service.LeaveAsync(_me, rideId);   // no exception
        }

        [Fact]
        public async Task My_waiting_lists_show_the_ride_and_my_place()
        {
            var ride = StoredRide(b => b.WithDriverNamed("Elena", "Stojanova"));
            _waitlist.GetForUserAsync(_me).Returns(new List<WaitlistRow>
            {
                new() { Entry = new WaitlistEntry { CreatedAt = Now }, Ride = ride, Position = 2, WaitingCount = 5 }
            });

            var item = Assert.Single(await _service.GetMineAsync(_me));

            Assert.Equal("Skopje", item.FromCityName);
            Assert.Equal("Elena", item.DriverName);
            Assert.Equal(2, item.Position);
            Assert.Equal(5, item.WaitingCount);
            Assert.Equal(Now, item.JoinedAt);
        }

        // ------------------------------------------------------------------ a seat opens up

        [Fact]
        public async Task When_a_seat_opens_everyone_waiting_hears_at_once()
        {
            var ride = StoredRide();
            var ana = Guid.NewGuid();
            var bojan = Guid.NewGuid();
            _rides.GetCurrentSeatsAsync(ride.Id).Returns(1);
            _waitlist.GetUserIdsAsync(ride.Id).Returns(new List<Guid> { ana, bojan });

            await _service.NotifySeatFreedAsync(ride.Id);

            await _notifications.Received(1).NotifyAsync(
                Arg.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { ana, bojan })),
                NotificationTypes.WaitlistSeatOpen,
                "A seat opened up on Skopje → Ohrid (Sat 14 Nov at 14:00). Request it now, first come, first served.",
                "/waiting-lists",
                ride.Id);
        }

        [Fact]
        public async Task People_blocked_with_someone_on_the_ride_are_skipped()
        {
            var ride = StoredRide();
            var ana = Guid.NewGuid();
            var blocked = Guid.NewGuid();
            _rides.GetCurrentSeatsAsync(ride.Id).Returns(1);
            _waitlist.GetUserIdsAsync(ride.Id).Returns(new List<Guid> { ana, blocked });
            _blocks.AnyBlockBetweenAsync(blocked, Arg.Any<IEnumerable<Guid>>()).Returns(true);

            await _service.NotifySeatFreedAsync(ride.Id);

            await _notifications.Received(1).NotifyAsync(Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == ana),
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Guid?>());
        }

        [Fact]
        public async Task Nobody_is_told_if_the_seat_was_taken_again_already()
        {
            var ride = StoredRide();
            _rides.GetCurrentSeatsAsync(ride.Id).Returns(0);
            _waitlist.GetUserIdsAsync(ride.Id).Returns(new List<Guid> { Guid.NewGuid() });

            await _service.NotifySeatFreedAsync(ride.Id);

            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        [Fact]
        public async Task Nobody_is_told_about_a_ride_that_already_left()
        {
            var ride = StoredRide(b => b.Departing(Now.AddMinutes(-5)));
            _rides.GetCurrentSeatsAsync(ride.Id).Returns(1);
            _waitlist.GetUserIdsAsync(ride.Id).Returns(new List<Guid> { Guid.NewGuid() });

            await _service.NotifySeatFreedAsync(ride.Id);

            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        [Fact]
        public async Task An_empty_waiting_list_sends_nothing()
        {
            var ride = StoredRide();
            _rides.GetCurrentSeatsAsync(ride.Id).Returns(1);
            _waitlist.GetUserIdsAsync(ride.Id).Returns(new List<Guid>());

            await _service.NotifySeatFreedAsync(ride.Id);

            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        [Fact]
        public async Task A_failure_while_notifying_never_breaks_the_action_that_freed_the_seat()
        {
            var rideId = Guid.NewGuid();
            _rides.GetByIdAsync(rideId).ThrowsAsync(new Exception("database down"));

            await _service.NotifySeatFreedAsync(rideId);   // no exception
        }

        // ------------------------------------------------------------------ the ride is cancelled

        [Theory]
        [InlineData(false, "cancelled")]
        [InlineData(true, "removed")]
        public async Task People_waiting_hear_when_the_ride_is_cancelled_or_removed(bool deleted, string word)
        {
            var ride = StoredRide();
            var ana = Guid.NewGuid();
            _waitlist.GetUserIdsAsync(ride.Id).Returns(new List<Guid> { ana });

            await _service.NotifyRideCancelledAsync(ride, deleted);

            // a removed ride has no page to link to, so no ride id
            await _notifications.Received(1).NotifyAsync(Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == ana),
                NotificationTypes.WaitlistRideCancelled, $"The ride Skopje → Ohrid you were waiting for was {word}", "/",
                deleted ? null : ride.Id);
        }
    }
}
