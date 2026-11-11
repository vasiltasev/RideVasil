using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;

namespace RideVasil.Tests.Services
{
    // Unit tests for NotificationService: the bell.
    public class NotificationServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly INotificationRepository _repository = Substitute.For<INotificationRepository>();
        private readonly IRealtimeNotifier _realtime = Substitute.For<IRealtimeNotifier>();
        private readonly NotificationService _service;

        private readonly Guid _ana = Guid.NewGuid();
        private readonly Guid _bojan = Guid.NewGuid();
        private readonly Guid _rideId = Guid.NewGuid();

        public NotificationServiceTests()
        {
            _service = new NotificationService(_repository, _realtime, _clock);
        }

        // ------------------------------------------------------------------ sending

        [Fact]
        public async Task Each_user_gets_one_unread_notification_even_if_listed_twice()
        {
            List<Notification>? saved = null;
            await _repository.AddRangeAsync(Arg.Do<IEnumerable<Notification>>(n => saved = n.ToList()));

            await _service.NotifyAsync(new[] { _ana, _bojan, _ana }, NotificationTypes.RideCancelled, "The ride was cancelled", "/", _rideId);

            Assert.NotNull(saved);
            Assert.Equal(2, saved!.Count);
            Assert.All(saved, n =>
            {
                Assert.False(n.IsRead);
                Assert.Equal("The ride was cancelled", n.Message);
                Assert.Equal(NotificationTypes.RideCancelled, n.Type);
                Assert.Equal(_rideId, n.RideId);
                Assert.Equal(_clock.GetUtcNow().UtcDateTime, n.CreatedAt);
            });
        }

        [Fact]
        public async Task Connected_users_are_told_live()
        {
            await _service.NotifyAsync(new[] { _ana }, NotificationTypes.RideReminder, "Your ride leaves in 1 hour", null, _rideId);

            await _realtime.Received(1).NotificationsChangedAsync(Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == _ana));
        }

        [Fact]
        public async Task Nobody_to_notify_does_nothing()
        {
            await _service.NotifyAsync(Array.Empty<Guid>(), NotificationTypes.RideReminder, "x", null, null);

            await _repository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<Notification>>());
            await _realtime.DidNotReceive().NotificationsChangedAsync(Arg.Any<IEnumerable<Guid>>());
        }

        [Fact]
        public async Task A_failed_live_update_still_keeps_the_saved_notification()
        {
            _realtime.NotificationsChangedAsync(Arg.Any<IEnumerable<Guid>>()).ThrowsAsync(new Exception("hub down"));

            await _service.NotifyAsync(new[] { _ana }, NotificationTypes.RideReminder, "x", null, null);   // no exception

            await _repository.Received(1).AddRangeAsync(Arg.Any<IEnumerable<Notification>>());
        }

        [Fact]
        public async Task A_database_error_never_breaks_the_action_that_sent_it()
        {
            _repository.AddRangeAsync(Arg.Any<IEnumerable<Notification>>()).ThrowsAsync(new Exception("database down"));

            await _service.NotifyAsync(new[] { _ana }, NotificationTypes.RideReminder, "x", null, null);   // no exception
        }

        // ------------------------------------------------------------------ sending only once (reminders)

        [Fact]
        public async Task Notify_once_skips_people_who_already_got_it()
        {
            _repository.GetNotifiedUserIdsAsync(_rideId, NotificationTypes.RideReminder).Returns(new List<Guid> { _ana });

            var sent = await _service.NotifyOnceAsync(new[] { _ana, _bojan }, NotificationTypes.RideReminder, "Leaving soon", null, _rideId);

            Assert.Equal(1, sent);
            await _repository.Received(1).AddRangeAsync(Arg.Is<IEnumerable<Notification>>(n => n.Single().UserId == _bojan));
        }

        [Fact]
        public async Task Notify_once_sends_nothing_when_everyone_already_got_it()
        {
            _repository.GetNotifiedUserIdsAsync(_rideId, NotificationTypes.RideReminder).Returns(new List<Guid> { _ana });

            var sent = await _service.NotifyOnceAsync(new[] { _ana }, NotificationTypes.RideReminder, "Leaving soon", null, _rideId);

            Assert.Equal(0, sent);
            await _repository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<Notification>>());
        }

        [Fact]
        public async Task Notify_once_returns_0_when_the_check_fails()
        {
            _repository.GetNotifiedUserIdsAsync(_rideId, Arg.Any<string>()).ThrowsAsync(new Exception("database down"));

            Assert.Equal(0, await _service.NotifyOnceAsync(new[] { _ana }, NotificationTypes.RideReminder, "x", null, _rideId));
        }

        // ------------------------------------------------------------------ reading

        [Fact]
        public async Task The_bell_shows_the_latest_30()
        {
            _repository.GetForUserAsync(_ana, 30).Returns(new List<Notification>
            {
                new() { Id = Guid.NewGuid(), UserId = _ana, Type = NotificationTypes.RideAlert, Message = "New ride", Link = "/", IsRead = true }
            });

            var item = Assert.Single(await _service.GetMineAsync(_ana));

            Assert.Equal("New ride", item.Message);
            Assert.True(item.IsRead);
        }

        [Fact]
        public async Task The_unread_count_comes_from_the_database()
        {
            _repository.CountUnreadAsync(_ana).Returns(7);

            Assert.Equal(7, await _service.GetUnreadCountAsync(_ana));
        }

        [Fact]
        public async Task Marking_someone_elses_notification_read_says_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.MarkReadAsync(Guid.NewGuid(), _ana));
            Assert.Equal("Notification not found", ex.Message);
        }

        [Fact]
        public async Task Marking_read_and_all_read_reach_the_database()
        {
            var id = Guid.NewGuid();
            _repository.MarkReadAsync(id, _ana).Returns(true);

            await _service.MarkReadAsync(id, _ana);
            await _service.MarkAllReadAsync(_ana);

            await _repository.Received(1).MarkReadAsync(id, _ana);
            await _repository.Received(1).MarkAllReadAsync(_ana);
        }

        [Fact]
        public void The_route_text_uses_an_arrow()
        {
            Assert.Equal("Skopje → Ohrid", NotificationService.Route(Builders.RideBuilder.ARide().Build()));
        }
    }
}
