using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Messages;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for RideMessageService: the chat of a ride.
    // The most important rule here is privacy: only the driver and ACCEPTED passengers
    // may read or write. Pending, declined and removed passengers, and strangers, may not.
    public class RideMessageServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IRideMessageRepository _messages = Substitute.For<IRideMessageRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRealtimeNotifier _realtime = Substitute.For<IRealtimeNotifier>();
        private readonly RideMessageService _service;

        private readonly Guid _ana = Guid.NewGuid();       // accepted passenger
        private readonly Guid _bojan = Guid.NewGuid();     // pending request only
        private readonly Guid _stranger = Guid.NewGuid();  // nothing to do with the ride
        private readonly Ride _ride;

        private DateTime Now => _clock.GetUtcNow().UtcDateTime;

        public RideMessageServiceTests()
        {
            _service = new RideMessageService(_rides, _requests, _messages, _users, _realtime, _clock);

            _ride = ARide().Active().WithAcceptedPassenger(_ana).WithPendingRequest(_bojan).Build();
            _rides.GetByIdAsync(_ride.Id).Returns(_ride);
            // the repository returns only ACCEPTED passengers, like the real query
            _requests.GetAcceptedPassengerIds(_ride.Id).Returns(new List<Guid> { _ana });
            _users.GetByIdAsync(_ana).Returns(new User { Id = _ana, Name = "Ana", ProfilePictureUrl = "/uploads/ana.jpg" });
        }

        private static IEnumerable<Guid> Recipients(params Guid[] expected) =>
            Arg.Is<IEnumerable<Guid>>(ids => ids.ToHashSet().SetEquals(expected));

        // ------------------------------------------------------------------ who may take part

        // a [Theory] with a "who" label: the same rule checked for every kind of outsider
        [Theory]
        [InlineData("pending")]
        [InlineData("stranger")]
        public async Task Outsiders_cant_read_write_or_mark_the_chat_read(string who)
        {
            var userId = who == "pending" ? _bojan : _stranger;

            var read = await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetMessages(_ride.Id, userId));
            var write = await Assert.ThrowsAsync<ForbiddenException>(() => _service.SendMessage(_ride.Id, userId, "Hi"));
            var mark = await Assert.ThrowsAsync<ForbiddenException>(() => _service.MarkRead(_ride.Id, userId));

            Assert.All(new[] { read, write, mark }, ex => Assert.Equal("You are not part of this ride", ex.Message));
            await _messages.DidNotReceive().AddAsync(Arg.Any<RideMessage>());
            await _messages.DidNotReceive().GetRideMessagesAsync(Arg.Any<Guid>());
        }

        [Fact]
        public async Task A_passenger_removed_from_the_ride_loses_the_chat()
        {
            // after removal the repository no longer lists Ana as accepted
            _requests.GetAcceptedPassengerIds(_ride.Id).Returns(new List<Guid>());

            await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetMessages(_ride.Id, _ana));
        }

        [Fact]
        public async Task An_unknown_ride_says_not_found()
        {
            var id = Guid.NewGuid();

            Assert.Equal("Ride not found", (await Assert.ThrowsAsync<NotFoundException>(() => _service.GetMessages(id, _ana))).Message);
            Assert.Equal("Ride not found", (await Assert.ThrowsAsync<NotFoundException>(() => _service.SendMessage(id, _ana, "Hi"))).Message);
            Assert.Equal("Ride not found", (await Assert.ThrowsAsync<NotFoundException>(() => _service.MarkRead(id, _ana))).Message);
        }

        // ------------------------------------------------------------------ reading

        [Fact]
        public async Task The_driver_and_accepted_passengers_can_read_the_chat()
        {
            var marko = new User { Id = _ride.DriverId, Name = "Marko" };
            _messages.GetRideMessagesAsync(_ride.Id).Returns(new List<RideMessage>
            {
                new() { Id = Guid.NewGuid(), RideId = _ride.Id, SenderId = marko.Id, Sender = marko, Text = "I'll wait at the bus station", CreatedAt = Now }
            });

            var asDriver = await _service.GetMessages(_ride.Id, _ride.DriverId);
            var asPassenger = await _service.GetMessages(_ride.Id, _ana);

            var message = Assert.Single(asPassenger);
            Assert.Equal("Marko", message.SenderName);
            Assert.Equal("I'll wait at the bus station", message.Text);
            Assert.Single(asDriver);
        }

        [Fact]
        public async Task Marking_read_saves_the_current_time()
        {
            await _service.MarkRead(_ride.Id, _ana);

            await _messages.Received(1).MarkReadAsync(_ana, _ride.Id, Now);
        }

        [Fact]
        public async Task Unread_counts_are_passed_through_per_ride()
        {
            var rideId = Guid.NewGuid();
            _messages.GetUnreadCountsAsync(_ana).Returns(new List<(Guid RideId, bool AsDriver, int Count)> { (rideId, false, 3) });

            var count = Assert.Single(await _service.GetUnreadCounts(_ana));

            Assert.Equal(rideId, count.RideId);
            Assert.False(count.AsDriver);
            Assert.Equal(3, count.Count);
        }

        // ------------------------------------------------------------------ writing

        [Fact]
        public async Task A_message_is_saved_trimmed_and_pushed_live_to_everyone_on_the_ride()
        {
            var response = await _service.SendMessage(_ride.Id, _ana, "  See you at 8  ");

            Assert.Equal("See you at 8", response.Text);
            Assert.Equal("Ana", response.SenderName);
            Assert.Equal(Now, response.CreatedAt);
            await _messages.Received(1).AddAsync(Arg.Is<RideMessage>(m =>
                m.RideId == _ride.Id && m.SenderId == _ana && m.Text == "See you at 8" && m.CreatedAt == Now));
            // driver + accepted passengers (the sender too, so their other tabs update); never pending Bojan
            await _realtime.Received(1).MessageCreatedAsync(Recipients(_ana, _ride.DriverId), Arg.Is<MessageResponse>(m => m.Id == response.Id));
        }

        [Fact]
        public async Task The_driver_can_write_too()
        {
            await _service.SendMessage(_ride.Id, _ride.DriverId, "Leaving on time");

            await _messages.Received(1).AddAsync(Arg.Is<RideMessage>(m => m.SenderId == _ride.DriverId));
        }

        [Theory]
        [InlineData("")]
        [InlineData("    ")]
        public async Task An_empty_message_is_refused(string text)
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.SendMessage(_ride.Id, _ana, text));

            Assert.Equal("Message can't be empty", ex.Message);
            await _messages.DidNotReceive().AddAsync(Arg.Any<RideMessage>());
        }

        [Fact]
        public async Task A_message_can_be_at_most_1000_characters()
        {
            await _service.SendMessage(_ride.Id, _ana, new string('x', 1000));   // exactly the limit is fine

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.SendMessage(_ride.Id, _ana, new string('x', 1001)));
            Assert.Equal("Message can be at most 1000 characters", ex.Message);
        }

        [Fact]
        public async Task A_failed_live_push_still_keeps_the_message()
        {
            // clients that missed the push pick the message up on their next poll
            _realtime.MessageCreatedAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<MessageResponse>()).ThrowsAsync(new Exception("hub down"));

            var response = await _service.SendMessage(_ride.Id, _ana, "Hi");   // no exception

            Assert.Equal("Hi", response.Text);
            await _messages.Received(1).AddAsync(Arg.Any<RideMessage>());
        }
    }
}
