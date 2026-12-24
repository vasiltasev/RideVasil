using System.Net.Http.Json;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Localization;

namespace RideVasil.IntegrationTests.Tests
{
    // The website sends the chosen language in the Accept-Language header with every request.
    public class LanguageTests : IntegrationTest
    {
        public LanguageTests(ApiFactory factory) : base(factory) { }

        private static void Speak(TestUser user, string language)
        {
            user.Client.DefaultRequestHeaders.Remove("Accept-Language");
            user.Client.DefaultRequestHeaders.Add("Accept-Language", language);
        }

        [Fact]
        public async Task Errors_and_notifications_follow_the_language_of_the_request()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));

            Speak(ana, "mk");
            Assert.Equal("Веќе побаравте место во ова возење",
                await Message(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId })));
            Speak(ana, "en");
            Assert.Equal("Ride already requested",
                await Message(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId })));

            // the same saved notification, read in both languages
            Speak(driver, "mk");
            Assert.Equal("Ana Test бара место за возењето Скопје → Охрид",
                (await Json(await driver.Client.GetAsync("/api/notifications")))[0].GetProperty("message").GetString());
            Speak(driver, "en");
            Assert.Equal("Ana Test requested a seat on Skopje → Ohrid",
                (await Json(await driver.Client.GetAsync("/api/notifications")))[0].GetProperty("message").GetString());
        }

        [Fact]
        public async Task Every_city_in_the_database_has_a_macedonian_name_and_is_found_by_it()
        {
            await using var db = Factory.NewDbContext();
            Assert.All(db.Cities.Select(c => c.Name).ToList(), name => Assert.Contains(name, MacedonianTexts.Cities.Keys));

            var found = await Json(await NewClient().GetAsync("/api/cities/search?query=" + Uri.EscapeDataString("охр")));

            Assert.Equal("Ohrid", found[0].GetProperty("name").GetString());
        }
    }
}
