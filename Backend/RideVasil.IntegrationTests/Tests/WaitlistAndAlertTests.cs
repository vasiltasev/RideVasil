using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Helpers;

namespace RideVasil.IntegrationTests.Tests
{
    // Waiting lists for full rides and ride alerts for followed routes: both are mostly SQL
    // (positions, matching), so they are worth checking against a real database.
    public class WaitlistAndAlertTests : IntegrationTest
    {
        public WaitlistAndAlertTests(ApiFactory factory) : base(factory) { }

        private async Task<(TestUser Driver, TestUser Ana, Guid RideId)> FullRide()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver, seats: 1);
            await JoinRideAsync(ana, driver, rideId);
            return (driver, ana, rideId);
        }

        // ------------------------------------------------------------------ waiting lists

        [Fact]
        public async Task People_waiting_for_a_full_ride_get_their_place_in_line()
        {
            var (_, _, rideId) = await FullRide();
            var bojan = await RegisterAsync("Bojan");
            var cveta = await RegisterAsync("Cveta");

            var first = await Json(await bojan.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));
            var second = await Json(await cveta.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));

            Assert.Equal(1, first.GetProperty("position").GetInt32());
            Assert.Equal(2, second.GetProperty("position").GetInt32());

            var mine = Assert.Single((await Json(await cveta.Client.GetAsync("/api/waitlists"))).EnumerateArray());
            Assert.Equal(2, mine.GetProperty("position").GetInt32());
            Assert.Equal(2, mine.GetProperty("waitingCount").GetInt32());

            // Bojan leaves the line, so Cveta moves up
            await EnsureSuccess(await bojan.Client.DeleteAsync($"/api/rides/{rideId}/waitlist"));
            Assert.Equal(1, (await Json(await cveta.Client.GetAsync("/api/waitlists")))[0].GetProperty("position").GetInt32());
        }

        [Fact]
        public async Task A_ride_with_free_seats_has_no_waiting_list()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver, seats: 2);

            var response = await (await RegisterAsync("Bojan")).Client.PostAsync($"/api/rides/{rideId}/waitlist", null);

            Assert.Equal("This ride has free seats. Request a seat instead.", await Message(response));
        }

        [Fact]
        public async Task When_a_seat_opens_everyone_waiting_hears_except_people_with_a_block()
        {
            var (driver, ana, rideId) = await FullRide();
            var bojan = await RegisterAsync("Bojan");
            var cveta = await RegisterAsync("Cveta");
            await EnsureSuccess(await bojan.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));
            await EnsureSuccess(await cveta.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));
            // the driver blocks Cveta after she joined the line
            await EnsureSuccess(await driver.Client.PostAsync($"/api/blocks/{cveta.Id}", null));

            await EnsureSuccess(await ana.Client.PostAsync($"/api/riderequests/{rideId}/leave", null));

            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "WaitlistSeatOpen" && n.RideId == rideId);
            Assert.DoesNotContain(await NotificationsOf(cveta.Id), n => n.Type == "WaitlistSeatOpen");
        }

        [Fact]
        public async Task Requesting_the_freed_seat_takes_you_off_the_waiting_list()
        {
            var (_, ana, rideId) = await FullRide();
            var bojan = await RegisterAsync("Bojan");
            await EnsureSuccess(await bojan.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));
            await EnsureSuccess(await ana.Client.PostAsync($"/api/riderequests/{rideId}/leave", null));

            await EnsureSuccess(await bojan.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));

            Assert.Equal(0, (await Json(await bojan.Client.GetAsync("/api/waitlists"))).GetArrayLength());
        }

        [Fact]
        public async Task People_waiting_hear_when_the_ride_is_cancelled()
        {
            var (driver, _, rideId) = await FullRide();
            var bojan = await RegisterAsync("Bojan");
            await EnsureSuccess(await bojan.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));

            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{rideId}/cancel", null));

            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "WaitlistRideCancelled");
        }

        [Fact]
        public async Task Raising_the_seat_count_tells_the_waiting_list()
        {
            var (driver, _, rideId) = await FullRide();
            var bojan = await RegisterAsync("Bojan");
            await EnsureSuccess(await bojan.Client.PostAsync($"/api/rides/{rideId}/waitlist", null));

            await EnsureSuccess(await driver.Client.PatchAsJsonAsync($"/api/rides/{rideId}/seats", new { availableSeats = 1 }));

            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "WaitlistSeatOpen");
        }

        // ------------------------------------------------------------------ ride alerts

        [Fact]
        public async Task Publishing_a_ride_notifies_people_following_the_route_but_not_others()
        {
            var follower = await RegisterAsync("Ana");
            var otherRoute = await RegisterAsync("Bojan");
            var driver = await RegisterAsync("Marko");
            await EnsureSuccess(await follower.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid") }));
            await EnsureSuccess(await otherRoute.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Bitola") }));
            // the driver's own alert on the route: no point telling them about their own ride
            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid") }));

            var rideId = await CreateActiveRideAsync(driver, price: 450);

            var alert = Assert.Single(await NotificationsOf(follower.Id), n => n.Type == "RideAlert");
            Assert.Equal(rideId, alert.RideId);
            Assert.Contains("450 MKD", alert.Message);
            Assert.StartsWith("/?from=", alert.Link);
            Assert.DoesNotContain(await NotificationsOf(otherRoute.Id), n => n.Type == "RideAlert");
            Assert.DoesNotContain(await NotificationsOf(driver.Id), n => n.Type == "RideAlert");
        }

        [Fact]
        public async Task A_dated_alert_matches_the_local_day_of_the_ride()
        {
            // 23:30 UTC is already the next day in Skopje
            var departureUtc = DateTime.UtcNow.Date.AddDays(5).AddHours(23).AddMinutes(30);
            var localDay = DateOnly.FromDateTime(LocalTime.FromUtc(departureUtc));
            var rightDay = await RegisterAsync("Ana");
            var utcDay = await RegisterAsync("Bojan");
            await EnsureSuccess(await rightDay.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid"), date = localDay.ToString("yyyy-MM-dd") }));
            await EnsureSuccess(await utcDay.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid"), date = localDay.AddDays(-1).ToString("yyyy-MM-dd") }));

            await CreateActiveRideAsync(await RegisterAsync("Marko"), departureUtc: departureUtc);

            Assert.Contains(await NotificationsOf(rightDay.Id), n => n.Type == "RideAlert");
            Assert.DoesNotContain(await NotificationsOf(utcDay.Id), n => n.Type == "RideAlert");
        }

        [Fact]
        public async Task Past_alerts_are_hidden_and_the_limit_is_10()
        {
            var ana = await RegisterAsync("Ana");
            var cities = new[] { "Bitola", "Ohrid", "Strumica", "Tetovo", "Kumanovo" };
            for (var i = 0; i < 10; i++)
            {
                var from = cities[i % 5];
                var to = cities[(i / 5 + i + 1) % 5];
                await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId(from), toCityId = await CityId(to), date = DateTime.UtcNow.AddDays(i + 1).ToString("yyyy-MM-dd") }));
            }

            var eleventh = await ana.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid") });
            Assert.Equal("You can have at most 10 ride alerts. Delete one in My journeys → Ride alerts.", await Message(eleventh));

            // an alert whose day has passed no longer counts and isn't listed
            await using (var db = Factory.NewDbContext())
            {
                var oldest = await db.RideAlerts.OrderBy(a => a.Date).FirstAsync();
                oldest.Date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3));
                await db.SaveChangesAsync();
            }
            Assert.Equal(9, (await Json(await ana.Client.GetAsync("/api/ride-alerts"))).GetArrayLength());
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid") }));
        }

        [Fact]
        public async Task You_can_only_delete_your_own_alert()
        {
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/ride-alerts", new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid") }));
            Guid alertId;
            await using (var db = Factory.NewDbContext())
                alertId = await db.RideAlerts.Select(a => a.Id).SingleAsync();

            Assert.Equal(HttpStatusCode.NotFound, (await bojan.Client.DeleteAsync($"/api/ride-alerts/{alertId}")).StatusCode);
            await EnsureSuccess(await ana.Client.DeleteAsync($"/api/ride-alerts/{alertId}"));
            Assert.Equal(0, (await Json(await ana.Client.GetAsync("/api/ride-alerts"))).GetArrayLength());
        }
    }
}
