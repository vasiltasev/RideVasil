using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // Seats, races and the rules the DATABASE enforces (unique indexes, cascading deletes).
    // The race tests send requests at the same moment with Task.WhenAll: each request gets its own
    // database connection, so PostgreSQL really has to handle them at once.
    public class SeatsAndDatabaseRulesTests : IntegrationTest
    {
        public SeatsAndDatabaseRulesTests(ApiFactory factory) : base(factory) { }

        private async Task<int> FreeSeats(Guid rideId)
        {
            await using var db = Factory.NewDbContext();
            return await db.Rides.Where(r => r.Id == rideId).Select(r => r.AvailableSeats).SingleAsync();
        }

        [Fact]
        public async Task Accepting_a_passenger_takes_a_seat_and_shows_them_on_the_ride()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver, seats: 3);

            await JoinRideAsync(ana, driver, rideId);

            Assert.Equal(2, await FreeSeats(rideId));
            var asAna = await Json(await ana.Client.GetAsync($"/api/rides/{rideId}"));
            Assert.Equal((int)RideRequestStatus.Accepted, asAna.GetProperty("myRequestStatus").GetInt32());
        }

        [Fact]
        public async Task A_full_ride_sends_new_passengers_to_the_waiting_list()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver, seats: 1);
            await JoinRideAsync(await RegisterAsync("Ana"), driver, rideId);

            var late = await (await RegisterAsync("Bojan")).Client.PostAsJsonAsync("/api/riderequests/request", new { rideId });

            Assert.Equal(HttpStatusCode.BadRequest, late.StatusCode);
            Assert.Equal("This ride is full. Join the waiting list instead.", await Message(late));
        }

        [Fact]
        public async Task Two_accepts_for_the_last_seat_at_the_same_moment_give_exactly_one_passenger()
        {
            // a few rounds, so the two requests really overlap at least once
            for (var round = 0; round < 5; round++)
            {
                await Factory.ResetDatabaseAsync();
                var driver = await RegisterAsync("Marko");
                var ana = await RegisterAsync("Ana");
                var bojan = await RegisterAsync("Bojan");
                var rideId = await CreateActiveRideAsync(driver, seats: 1);
                await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));
                await EnsureSuccess(await bojan.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));
                var anaRequest = await RequestIdAsync(rideId, ana.Id);
                var bojanRequest = await RequestIdAsync(rideId, bojan.Id);

                var results = await Task.WhenAll(
                    driver.Client.PostAsJsonAsync("/api/riderequests/accept", new { rideRequestId = anaRequest }),
                    driver.Client.PostAsJsonAsync("/api/riderequests/accept", new { rideRequestId = bojanRequest }));

                Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
                Assert.Single(results, r => r.StatusCode == HttpStatusCode.BadRequest);
                Assert.Equal(0, await FreeSeats(rideId));        // never -1
                await using var db = Factory.NewDbContext();
                Assert.Equal(1, await db.RideRequests.CountAsync(r => r.RideId == rideId && r.Status == RideRequestStatus.Accepted));
            }
        }

        [Fact]
        public async Task A_double_clicked_seat_request_creates_one_request_and_no_error_500()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);

            var results = await Task.WhenAll(
                ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }),
                ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));

            Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
            var refused = Assert.Single(results, r => r.StatusCode != HttpStatusCode.OK);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("Ride already requested", await Message(refused));
            await using var db = Factory.NewDbContext();
            Assert.Equal(1, await db.RideRequests.CountAsync(r => r.RideId == rideId));
        }

        [Fact]
        public async Task A_double_clicked_report_creates_one_report()
        {
            var ana = await RegisterAsync("Ana");
            var marko = await RegisterAsync("Marko");
            var report = new { reportedUserId = marko.Id, reason = (int)ReportReason.UnsafeDriving, comment = "Drove 160 km/h" };

            var results = await Task.WhenAll(
                ana.Client.PostAsJsonAsync("/api/reports", report),
                ana.Client.PostAsJsonAsync("/api/reports", report));

            Assert.Single(results, r => r.IsSuccessStatusCode);
            var refused = Assert.Single(results, r => !r.IsSuccessStatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("You already reported this user. Our team will review it.", await Message(refused));
            await using var db = Factory.NewDbContext();
            Assert.Equal(1, await db.UserReports.CountAsync());
        }

        [Fact]
        public async Task A_double_clicked_ride_alert_creates_one_alert()
        {
            var ana = await RegisterAsync("Ana");
            var alert = new { fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid") };

            var results = await Task.WhenAll(
                ana.Client.PostAsJsonAsync("/api/ride-alerts", alert),
                ana.Client.PostAsJsonAsync("/api/ride-alerts", alert));

            Assert.Single(results, r => r.IsSuccessStatusCode);
            var refused = Assert.Single(results, r => !r.IsSuccessStatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("You already have this alert", await Message(refused));
        }

        [Fact]
        public async Task An_admin_deleting_a_ride_removes_its_requests_and_chat_and_tells_the_passengers()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var admin = await CreateAdminAsync();
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "See you at 8" }));

            await EnsureSuccess(await admin.Client.DeleteAsync($"/api/admin/rides/{rideId}?reason=duplicate"));

            await using var db = Factory.NewDbContext();
            Assert.False(await db.Rides.AnyAsync(r => r.Id == rideId));
            Assert.False(await db.RideRequests.AnyAsync(r => r.RideId == rideId));       // cascade
            Assert.False(await db.RideMessages.AnyAsync(m => m.RideId == rideId));       // cascade
            // Ana's notification survives the ride (it has no ride id)
            Assert.True(await db.Notifications.AnyAsync(n => n.UserId == ana.Id && n.Type == "RideCancelled" && n.RideId == null));
            Assert.True(await db.AdminAuditLogs.AnyAsync(l => l.Action == "DeleteRide" && l.TargetId == rideId));
        }
    }
}
