using System.Net;
using System.Net.Http.Json;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // Rating each other after a ride, and how ratings show up on profiles.
    public class RatingTests : IntegrationTest
    {
        public RatingTests(ApiFactory factory) : base(factory) { }

        private async Task<(TestUser Driver, TestUser Ana, Guid RideId)> CompletedRideWithAna()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await CompleteRideAsync(driver, rideId);
            return (driver, ana, rideId);
        }

        [Fact]
        public async Task A_rating_shows_on_the_profile_and_reviews_page()
        {
            var (driver, ana, rideId) = await CompletedRideWithAna();

            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = driver.Id, score = 4, comment = "  On time  " }));

            var reviews = await Json(await ana.Client.GetAsync($"/api/ratings/user/{driver.Id}"));
            var review = Assert.Single(reviews.EnumerateArray());
            Assert.Equal("On time", review.GetProperty("comment").GetString());
            Assert.Equal("Ana", review.GetProperty("fromUserName").GetString());

            Assert.Equal(4.0, (await Json(await ana.Client.GetAsync($"/api/ratings/user/{driver.Id}/average"))).GetDouble());
            var profile = await Json(await ana.Client.GetAsync($"/api/users/{driver.Id}"));
            Assert.Equal(1, profile.GetProperty("totalRatings").GetInt32());
            Assert.Equal(1, profile.GetProperty("driverCompletedRides").GetInt32());
        }

        [Fact]
        public async Task Each_person_can_be_rated_once_per_ride()
        {
            var (driver, ana, rideId) = await CompletedRideWithAna();
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = driver.Id, score = 5 }));

            var second = await ana.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = driver.Id, score = 1 });

            Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
            Assert.Equal("You already rated this user", await Message(second));
        }

        [Fact]
        public async Task People_to_rate_disappear_once_rated()
        {
            var (driver, ana, rideId) = await CompletedRideWithAna();
            Assert.Equal(ana.Id, (await Json(await driver.Client.GetAsync($"/api/rides/{rideId}/participants-to-rate"))).GetProperty("passengers")[0].GetProperty("id").GetGuid());

            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = ana.Id, score = 5 }));

            var after = await Json(await driver.Client.GetAsync($"/api/rides/{rideId}/participants-to-rate"));
            Assert.Equal(0, after.GetProperty("passengers").GetArrayLength());
        }

        [Fact]
        public async Task Ratings_need_a_completed_ride_that_you_were_on()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var stranger = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);

            var tooEarly = await ana.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = driver.Id, score = 5 });
            Assert.Equal("Ratings allowed only for completed rides", await Message(tooEarly));

            await CompleteRideAsync(driver, rideId);
            var notOnRide = await stranger.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = driver.Id, score = 1 });
            Assert.Equal("You did not participate in this ride", await Message(notOnRide));

            // and a stranger can't see who was on it either
            Assert.Equal(HttpStatusCode.Forbidden, (await stranger.Client.GetAsync($"/api/rides/{rideId}/participants")).StatusCode);
        }

        [Fact]
        public async Task A_public_profile_never_shows_email_or_phone()
        {
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");

            var profile = await bojan.Client.GetAsync($"/api/users/{ana.Id}");
            var text = await profile.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
            Assert.DoesNotContain(ana.Email, text);
            Assert.DoesNotContain("070 123 456", text);
            Assert.DoesNotContain("\"email\"", text);
        }
    }
}
