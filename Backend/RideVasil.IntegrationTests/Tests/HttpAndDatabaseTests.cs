using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // The basics every other test relies on: the schema built from the migrations, the seeded cities,
    // and the shape of responses (error JSON, enums as numbers, validation messages).
    public class HttpAndDatabaseTests : IntegrationTest
    {
        public HttpAndDatabaseTests(ApiFactory factory) : base(factory) { }

        [Fact]
        public async Task The_migrations_build_the_whole_schema_and_the_cities_are_seeded()
        {
            await using var db = Factory.NewDbContext();

            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.True(await db.Cities.CountAsync() > 20);
            Assert.True(await db.Cities.AnyAsync(c => c.Name == "Skopje"));
        }

        [Fact]
        public async Task Every_model_change_has_a_migration()
        {
            // fails if an entity or AppDbContext was changed without running
            // "dotnet ef migrations add": the tests would pass, but the real database wouldn't match
            await using var db = Factory.NewDbContext();

            Assert.False(db.Database.HasPendingModelChanges(),
                "The model has changes that no migration covers. Run: dotnet ef migrations add <Name> --project RideVasil.Repository --startup-project RideVasil.Web");
        }

        [Fact]
        public async Task City_search_reads_the_seeded_cities()
        {
            var user = await RegisterAsync();

            var response = await user.Client.GetAsync("/api/cities/search?query=Oh");

            await EnsureSuccess(response);
            var cities = await Json(response);
            Assert.Contains(cities.EnumerateArray(), c => c.GetProperty("name").GetString() == "Ohrid");
        }

        [Fact]
        public async Task An_unknown_ride_is_a_404_in_the_apps_error_format()
        {
            var user = await RegisterAsync();

            var response = await user.Client.GetAsync($"/api/rides/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var body = await Json(response);
            Assert.Equal(404, body.GetProperty("statusCode").GetInt32());
            Assert.Equal("Ride not found", body.GetProperty("message").GetString());
        }

        [Fact]
        public async Task Enums_are_sent_as_numbers_which_the_frontend_compares_against()
        {
            var driver = await RegisterAsync("Marko");
            var rideId = await CreateActiveRideAsync(driver);

            var ride = await Json(await driver.Client.GetAsync($"/api/rides/{rideId}"));

            Assert.Equal(1, ride.GetProperty("status").GetInt32());     // RideStatus.Active = 1
        }

        [Fact]
        public async Task A_badly_typed_field_gets_a_readable_message()
        {
            var driver = await RegisterAsync("Marko");

            var response = await driver.Client.PostAsync("/api/rides/create",
                new StringContent("{ \"fromCityId\": \"Skopje\" }", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("From city id has an invalid value", await Message(response));
        }
    }
}
