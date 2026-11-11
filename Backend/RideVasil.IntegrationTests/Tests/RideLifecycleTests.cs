using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // A ride from start to finish: posting, publishing, editing, seats, cancelling, completing,
    // and the driver's and passenger's ride lists.
    public class RideLifecycleTests : IntegrationTest
    {
        public RideLifecycleTests(ApiFactory factory) : base(factory) { }

        private async Task<List<Guid>> SearchSkopjeOhrid(TestUser searcher)
        {
            var response = await searcher.Client.GetAsync($"/api/rides/search?fromCityId={await CityId("Skopje")}&toCityId={await CityId("Ohrid")}");
            return (await Json(response)).EnumerateArray().Select(r => r.GetProperty("id").GetGuid()).ToList();
        }

        [Fact]
        public async Task A_new_ride_is_hidden_until_the_driver_publishes_it()
        {
            var driver = await RegisterAsync("Marko");
            var searcher = await RegisterAsync("Ana");
            var create = await driver.Client.PostAsJsonAsync("/api/rides/create", new
            {
                fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid"),
                departureTime = DateTime.UtcNow.AddDays(2), availableSeats = 3, pricePerSeat = 450,
                carMake = "Volkswagen", carModel = "Golf", carYear = 2019, licensePlate = "SK 1234 AB", carColor = "Gray"
            });
            var rideId = await create.Content.ReadFromJsonAsync<Guid>();

            Assert.Empty(await SearchSkopjeOhrid(searcher));

            // only the driver may publish it
            var byOther = await searcher.Client.PostAsync($"/api/rides/{rideId}/activate", null);
            Assert.Equal("Only driver can activate ride", await Message(byOther));

            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{rideId}/activate", null));
            Assert.Equal(new[] { rideId }, await SearchSkopjeOhrid(searcher));
        }

        [Fact]
        public async Task The_driver_can_edit_the_car_price_notes_and_offline_passengers()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);

            await EnsureSuccess(await driver.Client.PutAsJsonAsync($"/api/rides/{rideId}/driver-update", new
            {
                carMake = "Skoda", carModel = "Octavia", carYear = 2021, licensePlate = "bt 9999 cd", carColor = "Blue",
                pricePerSeat = 380, notes = "Small bags only",
                externalPassengers = new[] { new { id = (Guid?)null, name = "Dimitar", lastName = "Iliev" } }
            }));

            var ride = await Json(await driver.Client.GetAsync($"/api/rides/{rideId}"));
            Assert.Equal("Skoda", ride.GetProperty("carMake").GetString());
            Assert.Equal("BT 9999 CD", ride.GetProperty("licensePlate").GetString());   // cleaned up
            Assert.Equal(380, ride.GetProperty("pricePerSeat").GetDecimal());
            Assert.Equal("Small bags only", ride.GetProperty("notes").GetString());
            Assert.Equal("Dimitar", ride.GetProperty("externalPassengers")[0].GetProperty("name").GetString());
        }

        [Fact]
        public async Task Someone_else_cant_edit_a_ride()
        {
            var driver = await RegisterAsync("Marko");
            var other = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver);

            var response = await other.Client.PatchAsJsonAsync($"/api/rides/{rideId}/seats", new { availableSeats = 8 });

            Assert.Equal("Only driver can edit seats", await Message(response));
        }

        [Fact]
        public async Task Cancelling_tells_accepted_and_pending_passengers_and_cant_happen_twice()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await EnsureSuccess(await bojan.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));

            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{rideId}/cancel", null));

            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RideCancelled" && n.RideId == rideId);
            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "RideCancelled" && n.RideId == rideId);
            Assert.Equal("Ride already cancelled", await Message(await driver.Client.PostAsync($"/api/rides/{rideId}/cancel", null)));
        }

        [Fact]
        public async Task Completing_tells_the_passengers_to_rate_and_a_completed_ride_cant_be_cancelled()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);

            await CompleteRideAsync(driver, rideId);

            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RideCompleted");
            var cancel = await driver.Client.PostAsync($"/api/rides/{rideId}/cancel", null);
            Assert.Equal("Completed ride cannot be cancelled", await Message(cancel));
        }

        [Fact]
        public async Task The_drivers_and_passengers_ride_lists_show_the_right_rides()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var upcoming = await CreateActiveRideAsync(driver);
            var finished = await CreateActiveRideAsync(driver, to: "Bitola");
            await JoinRideAsync(ana, driver, upcoming);
            await JoinRideAsync(ana, driver, finished);
            await CompleteRideAsync(driver, finished);

            var myRides = await Json(await driver.Client.GetAsync("/api/rides/my"));
            Assert.Equal(2, myRides.GetArrayLength());
            Assert.All(myRides.EnumerateArray(), r => Assert.Equal("Ana", r.GetProperty("passengers")[0].GetProperty("name").GetString()));

            var anaUpcoming = (await Json(await ana.Client.GetAsync("/api/rides/upcoming"))).EnumerateArray().Select(r => r.GetProperty("id").GetGuid());
            Assert.Equal(new[] { upcoming }, anaUpcoming);

            var anaPast = await Json(await ana.Client.GetAsync("/api/rides/past"));
            var past = Assert.Single(anaPast.EnumerateArray());
            Assert.Equal(finished, past.GetProperty("rideId").GetGuid());
            Assert.False(past.GetProperty("isDriver").GetBoolean());

            var driverPast = Assert.Single((await Json(await driver.Client.GetAsync("/api/rides/past"))).EnumerateArray());
            Assert.True(driverPast.GetProperty("isDriver").GetBoolean());
        }

        // ------------------------------------------------------------------ seat requests

        [Fact]
        public async Task A_declined_request_keeps_the_seat_free_and_tells_the_passenger()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver, seats: 2);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));
            Assert.Contains(await NotificationsOf(driver.Id), n => n.Type == "RequestReceived");

            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/riderequests/reject", new { rideRequestId = await RequestIdAsync(rideId, ana.Id) }));

            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RequestDeclined");
            var mine = Assert.Single((await Json(await ana.Client.GetAsync("/api/riderequests/my"))).EnumerateArray());
            Assert.Equal((int)RideRequestStatus.Rejected, mine.GetProperty("status").GetInt32());
            await using var db = Factory.NewDbContext();
            Assert.Equal(2, await db.Rides.Where(r => r.Id == rideId).Select(r => r.AvailableSeats).SingleAsync());
        }

        [Fact]
        public async Task A_passenger_leaving_gives_the_seat_back_and_tells_the_driver()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver, seats: 1);
            await JoinRideAsync(ana, driver, rideId);

            await EnsureSuccess(await ana.Client.PostAsync($"/api/riderequests/{rideId}/leave", null));

            Assert.Contains(await NotificationsOf(driver.Id), n => n.Type == "PassengerLeft");
            await using var db = Factory.NewDbContext();
            Assert.Equal(1, await db.Rides.Where(r => r.Id == rideId).Select(r => r.AvailableSeats).SingleAsync());
        }

        [Fact]
        public async Task Withdrawing_a_pending_request_tells_the_driver()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));

            await EnsureSuccess(await ana.Client.PostAsync($"/api/riderequests/{await RequestIdAsync(rideId, ana.Id)}/cancel", null));

            Assert.Contains(await NotificationsOf(driver.Id), n => n.Type == "RequestCancelled");
        }

        [Fact]
        public async Task The_driver_removing_a_passenger_frees_the_seat_and_tells_them()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver, seats: 2);
            var requestId = await JoinRideAsync(ana, driver, rideId);

            await EnsureSuccess(await driver.Client.PostAsync($"/api/riderequests/{requestId}/driver-cancel", null));

            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RemovedFromRide");
            await using var db = Factory.NewDbContext();
            Assert.Equal(2, await db.Rides.Where(r => r.Id == rideId).Select(r => r.AvailableSeats).SingleAsync());
        }

        [Fact]
        public async Task Requests_on_your_own_unpublished_or_blocked_rides_are_refused()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);

            var own = await driver.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId });
            Assert.Equal("You cannot request your own ride", await Message(own));

            await EnsureSuccess(await driver.Client.PostAsync($"/api/blocks/{ana.Id}", null));
            var blocked = await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId });
            Assert.Equal("You can't request a seat on this ride", await Message(blocked));

            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{rideId}/cancel", null));
            var bojan = await RegisterAsync("Bojan");
            var cancelled = await bojan.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId });
            Assert.Equal(HttpStatusCode.BadRequest, cancelled.StatusCode);
            Assert.Equal("Ride is not active", await Message(cancelled));
        }
    }
}
