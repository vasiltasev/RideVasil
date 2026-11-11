using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.RideAlerts;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for RideAlertService: "tell me when someone posts Skopje -> Ohrid".
    public class RideAlertServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IRideAlertRepository _alerts = Substitute.For<IRideAlertRepository>();
        private readonly ICityRepository _cities = Substitute.For<ICityRepository>();
        private readonly INotificationService _notifications = Substitute.For<INotificationService>();
        private readonly RideAlertService _service;

        private readonly Guid _me = Guid.NewGuid();
        private static readonly DateOnly Today = new(2026, 11, 11);

        public RideAlertServiceTests()
        {
            _service = new RideAlertService(_alerts, _cities, _notifications, _clock);
            _cities.GetByIdAsync(1).Returns(new City { Id = 1, Name = "Skopje" });
            _cities.GetByIdAsync(2).Returns(new City { Id = 2, Name = "Ohrid" });
        }

        private static CreateRideAlertRequest SkopjeToOhrid(DateOnly? date = null) => new() { FromCityId = 1, ToCityId = 2, Date = date };

        // ------------------------------------------------------------------ creating

        [Fact]
        public async Task An_alert_is_saved_with_the_city_names()
        {
            var response = await _service.CreateAsync(_me, SkopjeToOhrid(Today.AddDays(3)));

            Assert.Equal("Skopje", response.FromCityName);
            Assert.Equal("Ohrid", response.ToCityName);
            Assert.Equal(Today.AddDays(3), response.Date);
            await _alerts.Received(1).AddAsync(Arg.Is<RideAlert>(a => a.UserId == _me && a.FromCityId == 1 && a.ToCityId == 2));
        }

        [Fact]
        public async Task An_alert_without_a_date_matches_any_day()
        {
            var response = await _service.CreateAsync(_me, SkopjeToOhrid());

            Assert.Null(response.Date);
        }

        [Fact]
        public async Task An_alert_for_today_is_fine()
        {
            await _service.CreateAsync(_me, SkopjeToOhrid(Today));

            await _alerts.Received(1).AddAsync(Arg.Any<RideAlert>());
        }

        [Fact]
        public async Task From_and_to_must_be_different()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, new CreateRideAlertRequest { FromCityId = 1, ToCityId = 1 }));
            Assert.Equal("From and To cities must be different", ex.Message);
        }

        [Fact]
        public async Task Both_cities_must_exist()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, new CreateRideAlertRequest { FromCityId = 1, ToCityId = 99 }));
            Assert.Equal("Please choose both cities from the list", ex.Message);
        }

        [Fact]
        public async Task A_past_date_is_refused()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, SkopjeToOhrid(Today.AddDays(-1))));
            Assert.Equal("The date is in the past", ex.Message);
        }

        [Fact]
        public async Task Today_means_today_in_North_Macedonia_not_in_UTC()
        {
            // 23:30 UTC on the 11th is already 00:30 on the 12th in Skopje, so the 11th is in the past
            _clock.SetUtcNow(new DateTimeOffset(2026, 11, 11, 23, 30, 0, TimeSpan.Zero));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, SkopjeToOhrid(Today)));
            Assert.Equal("The date is in the past", ex.Message);
        }

        [Fact]
        public async Task The_same_alert_cant_be_added_twice()
        {
            _alerts.ExistsAsync(_me, 1, 2, null).Returns(true);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, SkopjeToOhrid()));

            Assert.Equal("You already have this alert", ex.Message);
            await _alerts.DidNotReceive().AddAsync(Arg.Any<RideAlert>());
        }

        [Fact]
        public async Task A_double_click_gives_the_same_message()
        {
            _alerts.AddAsync(Arg.Any<RideAlert>()).ThrowsAsync(new DbUpdateException("unique index"));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, SkopjeToOhrid()));
            Assert.Equal("You already have this alert", ex.Message);
        }

        [Fact]
        public async Task You_can_have_at_most_10_alerts()
        {
            _alerts.CountActiveAsync(_me, Today).Returns(10);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, SkopjeToOhrid()));
            Assert.Equal("You can have at most 10 ride alerts. Delete one in My journeys → Ride alerts.", ex.Message);
        }

        // ------------------------------------------------------------------ listing and deleting

        [Fact]
        public async Task My_alerts_are_asked_for_with_todays_local_date()
        {
            _alerts.GetForUserAsync(_me, Today).Returns(new List<RideAlert>
            {
                new() { Id = Guid.NewGuid(), FromCityId = 1, ToCityId = 2, FromCity = new City { Name = "Skopje" }, ToCity = new City { Name = "Ohrid" } }
            });

            var alert = Assert.Single(await _service.GetMineAsync(_me));

            Assert.Equal("Skopje", alert.FromCityName);
        }

        [Fact]
        public async Task Deleting_an_unknown_alert_says_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(_me, Guid.NewGuid()));
            Assert.Equal("Ride alert not found", ex.Message);
        }

        [Fact]
        public async Task Deleting_my_alert_works()
        {
            var id = Guid.NewGuid();
            _alerts.DeleteAsync(id, _me).Returns(true);

            await _service.DeleteAsync(_me, id);   // no exception
        }

        // ------------------------------------------------------------------ a new ride is posted

        // Saturday 14 Nov 13:00 UTC = 14:00 in North Macedonia
        private static Ride NewRide() => ARide().Active().Departing(new DateTime(2026, 11, 14, 13, 0, 0, DateTimeKind.Utc)).Build();

        [Fact]
        public async Task Matching_alerts_get_a_notification_that_opens_the_search()
        {
            var ride = NewRide();
            var ana = Guid.NewGuid();
            _alerts.GetMatchingUserIdsAsync(1, 2, new DateOnly(2026, 11, 14), ride.DriverId).Returns(new List<Guid> { ana });

            await _service.NotifyMatchesAsync(ride);

            await _notifications.Received(1).NotifyAsync(Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == ana),
                NotificationTypes.RideAlert,
                "New ride Skopje → Ohrid on Sat 14 Nov at 14:00 · 450 MKD",
                "/?from=1&fromName=Skopje&to=2&toName=Ohrid&date=2026-11-14",
                ride.Id);
        }

        [Fact]
        public async Task No_matching_alerts_sends_nothing()
        {
            var ride = NewRide();
            _alerts.GetMatchingUserIdsAsync(default, default, default, default).ReturnsForAnyArgs(new List<Guid>());

            await _service.NotifyMatchesAsync(ride);

            await _notifications.DidNotReceiveWithAnyArgs().NotifyAsync(default!, default!, default!, default, default);
        }

        [Fact]
        public async Task A_failure_never_breaks_publishing_the_ride()
        {
            _alerts.GetMatchingUserIdsAsync(default, default, default, default).ThrowsAsyncForAnyArgs(new Exception("database down"));

            await _service.NotifyMatchesAsync(NewRide());   // no exception
        }
    }
}
