using System.Net;
using System.Net.Http.Json;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // The bell (notifications), unread chat counts, blocks and saved cars.
    public class NotificationChatAndCarTests : IntegrationTest
    {
        public NotificationChatAndCarTests(ApiFactory factory) : base(factory) { }

        // ------------------------------------------------------------------ notifications

        [Fact]
        public async Task The_bell_counts_unread_notifications_and_marks_them_read()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);
            foreach (var name in new[] { "Ana", "Bojan" })
                await EnsureSuccess(await (await RegisterAsync(name)).Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));

            Assert.Equal(2, (await Json(await driver.Client.GetAsync("/api/notifications/unread-count"))).GetProperty("count").GetInt32());
            var list = await Json(await driver.Client.GetAsync("/api/notifications"));
            Assert.Equal(2, list.GetArrayLength());

            await EnsureSuccess(await driver.Client.PostAsync($"/api/notifications/{list[0].GetProperty("id").GetGuid()}/read", null));
            Assert.Equal(1, (await Json(await driver.Client.GetAsync("/api/notifications/unread-count"))).GetProperty("count").GetInt32());

            await EnsureSuccess(await driver.Client.PostAsync("/api/notifications/read-all", null));
            Assert.Equal(0, (await Json(await driver.Client.GetAsync("/api/notifications/unread-count"))).GetProperty("count").GetInt32());
        }

        [Fact]
        public async Task Someone_elses_notification_is_not_found()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);
            await EnsureSuccess(await (await RegisterAsync("Ana")).Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));
            var notificationId = (await NotificationsOf(driver.Id)).Single().Id;

            var response = await (await RegisterAsync("Bojan")).Client.PostAsync($"/api/notifications/{notificationId}/read", null);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // ------------------------------------------------------------------ chat

        [Fact]
        public async Task Unread_chat_messages_are_counted_per_ride_until_read()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await EnsureSuccess(await driver.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "Hi" }));
            await EnsureSuccess(await driver.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "Leaving at 8" }));

            var unread = Assert.Single((await Json(await ana.Client.GetAsync("/api/rides/messages/unread"))).EnumerateArray());
            Assert.Equal(rideId, unread.GetProperty("rideId").GetGuid());
            Assert.Equal(2, unread.GetProperty("count").GetInt32());
            Assert.False(unread.GetProperty("asDriver").GetBoolean());
            // your own messages never count as unread
            Assert.Equal(0, (await Json(await driver.Client.GetAsync("/api/rides/messages/unread"))).GetArrayLength());

            await EnsureSuccess(await ana.Client.PostAsync($"/api/rides/{rideId}/messages/read", null));
            Assert.Equal(0, (await Json(await ana.Client.GetAsync("/api/rides/messages/unread"))).GetArrayLength());
        }

        [Fact]
        public async Task Empty_and_too_long_messages_are_refused()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);

            Assert.Equal("Message can't be empty", await Message(await driver.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "   " })));
            Assert.Equal("Message can be at most 1000 characters", await Message(await driver.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = new string('x', 1001) })));
        }

        // ------------------------------------------------------------------ blocks

        [Fact]
        public async Task Blocks_are_listed_and_unblocking_shows_the_rides_again()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            await CreateActiveRideAsync(driver);
            var search = $"/api/rides/search?fromCityId={await CityId("Skopje")}&toCityId={await CityId("Ohrid")}";

            await EnsureSuccess(await ana.Client.PostAsync($"/api/blocks/{driver.Id}", null));
            var blocks = await Json(await ana.Client.GetAsync("/api/blocks"));
            Assert.Equal(driver.Id, Assert.Single(blocks.EnumerateArray()).GetProperty("userId").GetGuid());
            Assert.Equal(0, (await Json(await ana.Client.GetAsync(search))).GetArrayLength());

            await EnsureSuccess(await ana.Client.DeleteAsync($"/api/blocks/{driver.Id}"));
            Assert.Equal(1, (await Json(await ana.Client.GetAsync(search))).GetArrayLength());
        }

        [Fact]
        public async Task You_cant_block_yourself_or_an_admin()
        {
            var ana = await RegisterAsync("Ana");
            var admin = await CreateAdminAsync();

            Assert.Equal("You can't block yourself", await Message(await ana.Client.PostAsync($"/api/blocks/{ana.Id}", null)));
            Assert.Equal(HttpStatusCode.NotFound, (await ana.Client.PostAsync($"/api/blocks/{admin.Id}", null)).StatusCode);
        }

        // ------------------------------------------------------------------ saved cars

        private static object Car(string plate, bool isDefault = false) =>
            new { make = "Skoda", model = "Octavia", year = 2018, color = "Blue", licensePlate = plate, isDefault };

        [Fact]
        public async Task Saved_cars_keep_exactly_one_default()
        {
            var ana = await RegisterAsync("Ana");
            var first = await Json(await ana.Client.PostAsJsonAsync("/api/cars", Car("SK 1111 AA")));
            var second = await Json(await ana.Client.PostAsJsonAsync("/api/cars", Car("SK 2222 AA")));
            Assert.True(first.GetProperty("isDefault").GetBoolean());
            Assert.False(second.GetProperty("isDefault").GetBoolean());

            // switching the default goes through a unique index that allows one default per user
            await EnsureSuccess(await ana.Client.PostAsync($"/api/cars/{second.GetProperty("id").GetGuid()}/default", null));
            var cars = (await Json(await ana.Client.GetAsync("/api/cars"))).EnumerateArray().ToList();
            Assert.Single(cars, c => c.GetProperty("isDefault").GetBoolean());
            Assert.True(cars.Single(c => c.GetProperty("licensePlate").GetString() == "SK 2222 AA").GetProperty("isDefault").GetBoolean());

            // deleting the default hands it to the remaining car
            await EnsureSuccess(await ana.Client.DeleteAsync($"/api/cars/{second.GetProperty("id").GetGuid()}"));
            Assert.True((await Json(await ana.Client.GetAsync("/api/cars")))[0].GetProperty("isDefault").GetBoolean());
        }

        [Fact]
        public async Task Saved_cars_are_private_limited_to_5_and_plates_are_unique()
        {
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            for (var i = 1; i <= 5; i++)
                await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/cars", Car($"SK {i}{i}{i}{i} AA")));

            Assert.Equal("You can save at most 5 cars", await Message(await ana.Client.PostAsJsonAsync("/api/cars", Car("SK 9999 AA"))));
            Assert.Equal(0, (await Json(await bojan.Client.GetAsync("/api/cars"))).GetArrayLength());

            var anasCar = (await Json(await ana.Client.GetAsync("/api/cars")))[0].GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.NotFound, (await bojan.Client.DeleteAsync($"/api/cars/{anasCar}")).StatusCode);

            await EnsureSuccess(await bojan.Client.PostAsJsonAsync("/api/cars", Car("SK 1234 AB")));
            Assert.Equal("You already saved a car with this license plate", await Message(await bojan.Client.PostAsJsonAsync("/api/cars", Car("sk 1234 ab"))));
        }
    }
}
