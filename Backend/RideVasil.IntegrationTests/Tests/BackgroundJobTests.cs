using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Interfaces;

namespace RideVasil.IntegrationTests.Tests
{
    // The background jobs are switched off in tests (they run on timers), so these tests call
    // the same service methods the jobs call. What matters here is the SQL that picks the rides:
    // GetUnfinishedDepartedBeforeAsync and GetActiveDepartingBetweenAsync.
    public class BackgroundJobTests : IntegrationTest
    {
        public BackgroundJobTests(ApiFactory factory) : base(factory) { }

        private async Task<RideStatus> StatusOf(Guid rideId)
        {
            await using var db = Factory.NewDbContext();
            return await db.Rides.Where(r => r.Id == rideId).Select(r => r.Status).SingleAsync();
        }

        [Fact]
        public async Task Departed_rides_are_completed_if_someone_rode_and_cancelled_otherwise()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            var withPassenger = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, withPassenger);
            var empty = await CreateActiveRideAsync(driver, to: "Bitola");
            await EnsureSuccess(await bojan.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId = empty }));   // pending only
            var upcoming = await CreateActiveRideAsync(driver, to: "Strumica");
            // the first two left 3 hours ago
            await SetDepartureAsync(withPassenger, DateTime.UtcNow.AddHours(-3));
            await SetDepartureAsync(empty, DateTime.UtcNow.AddHours(-3));

            var changed = await WithService<IRideService, int>(s => s.FinishDepartedRidesAsync(TimeSpan.FromHours(2)));

            Assert.Equal(2, changed);
            Assert.Equal(RideStatus.Completed, await StatusOf(withPassenger));
            Assert.Equal(RideStatus.Cancelled, await StatusOf(empty));
            Assert.Equal(RideStatus.Active, await StatusOf(upcoming));
            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RideCompleted" && n.RideId == withPassenger);
            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "RideCancelled" && n.Message.Contains("expired"));
            Assert.Contains(await NotificationsOf(driver.Id), n => n.Type == "RideAutoCompleted");
            Assert.Contains(await NotificationsOf(driver.Id), n => n.Type == "RideAutoCancelled");

            // a second run finds nothing left to do
            Assert.Equal(0, await WithService<IRideService, int>(s => s.FinishDepartedRidesAsync(TimeSpan.FromHours(2))));
        }

        [Fact]
        public async Task Rides_still_inside_the_grace_period_are_left_alone()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);
            await SetDepartureAsync(rideId, DateTime.UtcNow.AddMinutes(-30));

            Assert.Equal(0, await WithService<IRideService, int>(s => s.FinishDepartedRidesAsync(TimeSpan.FromHours(2))));
            Assert.Equal(RideStatus.Active, await StatusOf(rideId));
        }

        [Fact]
        public async Task An_unpublished_ride_that_departed_is_cancelled_with_its_own_message()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);
            await using (var db = Factory.NewDbContext())
                await db.Rides.Where(r => r.Id == rideId).ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, RideStatus.Created)
                    .SetProperty(r => r.DepartureTime, DateTime.UtcNow.AddHours(-3)));

            await WithService<IRideService, int>(s => s.FinishDepartedRidesAsync(TimeSpan.FromHours(2)));

            Assert.Equal(RideStatus.Cancelled, await StatusOf(rideId));
            Assert.Contains(await NotificationsOf(driver.Id), n => n.Message.Contains("never published"));
        }

        [Fact]
        public async Task Departure_reminders_go_out_once_to_the_driver_and_passengers()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var soon = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, soon);
            var later = await CreateActiveRideAsync(driver, to: "Bitola");
            await SetDepartureAsync(soon, DateTime.UtcNow.AddMinutes(40));
            await SetDepartureAsync(later, DateTime.UtcNow.AddHours(5));

            var sent = await WithService<IRideService, int>(s => s.SendDepartureRemindersAsync(TimeSpan.FromHours(1)));

            Assert.Equal(2, sent);      // the driver and Ana, only for the ride leaving within the hour
            Assert.Single(await NotificationsOf(ana.Id), n => n.Type == "RideReminder" && n.RideId == soon);
            Assert.DoesNotContain(await NotificationsOf(driver.Id), n => n.Type == "RideReminder" && n.RideId == later);

            // the job runs every few minutes: nobody gets the same reminder twice
            Assert.Equal(0, await WithService<IRideService, int>(s => s.SendDepartureRemindersAsync(TimeSpan.FromHours(1))));
        }
    }
}
