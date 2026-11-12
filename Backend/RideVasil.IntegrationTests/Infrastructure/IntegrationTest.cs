using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RideVasil.Domain.Enums;
using RideVasil.Services.Interfaces;

namespace RideVasil.IntegrationTests.Infrastructure
{
    // A user registered through the API, with an HttpClient that sends their login token.
    public record TestUser(Guid Id, string Email, string Password, HttpClient Client, string RefreshToken);

    // Base class for every integration test: empties the database before each test and offers
    // helpers that keep the tests short ("register a user", "create an active ride", ...).
    [Collection(ApiCollection.Name)]
    public abstract class IntegrationTest : IAsyncLifetime
    {
        protected const string Password = "Secret123";

        protected readonly ApiFactory Factory;

        private static int _clientNumber;

        protected IntegrationTest(ApiFactory factory)
        {
            Factory = factory;
        }

        public Task InitializeAsync() => Factory.ResetDatabaseAsync();

        public Task DisposeAsync() => Task.CompletedTask;

        // Every client pretends to come from its own IP address. The login rate limit counts per IP,
        // and in-memory requests have no IP at all, so without this all tests would share one limit.
        // It works because the app trusts the X-Forwarded-For header (it runs behind a proxy in production).
        // the running app the helpers talk to; a test class can return a differently configured copy
        // (e.g. Factory.WithWebHostBuilder(...)) that still uses the same test database
        protected virtual WebApplicationFactory<Program> App => Factory;

        protected HttpClient NewClient()
        {
            var n = Interlocked.Increment(ref _clientNumber);
            var client = App.CreateClient();
            client.DefaultRequestHeaders.Add("X-Forwarded-For", $"10.{n / 65536 % 256}.{n / 256 % 256}.{n % 256}");
            return client;
        }

        protected static object Registration(string name, string email, Gender gender = Gender.Female) => new
        {
            name,
            lastName = "Test",
            email,
            password = Password,
            phone = "070 123 456",
            gender = (int)gender,
            dateOfBirth = "1995-05-20"
        };

        // registers through the API, optionally marks the email confirmed, and logs in
        protected async Task<TestUser> RegisterAsync(string name = "Ana", bool confirmed = true, Gender gender = Gender.Female)
        {
            var email = $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
            var client = NewClient();

            var register = await client.PostAsJsonAsync("/api/users/register", Registration(name, email, gender));
            await EnsureSuccess(register);

            if (confirmed)
            {
                // the confirmation-link flow itself has its own test; here we just flip the flag
                await using var db = Factory.NewDbContext();
                await db.Users.Where(u => u.Email == email).ExecuteUpdateAsync(s => s.SetProperty(u => u.EmailConfirmed, true));
            }

            return await LoginAsync(email, Password, client);
        }

        protected async Task<TestUser> LoginAsync(string email, string password, HttpClient? client = null)
        {
            client ??= NewClient();
            var response = await client.PostAsJsonAsync("/api/users/login", new { email, password });
            await EnsureSuccess(response);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());

            await using var db = Factory.NewDbContext();
            var id = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            return new TestUser(id, email, password, client, body.GetProperty("refreshToken").GetString()!);
        }

        // the first admin is created the same way the app does it on startup (Admin:Email / Admin:Password)
        protected async Task<TestUser> CreateAdminAsync()
        {
            const string email = "admin@ridefixer.test";
            using (var scope = App.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<IUserService>().EnsureAdminAccountAsync(email, "AdminPass123");

            return await LoginAsync(email, "AdminPass123");
        }

        protected async Task<int> CityId(string name)
        {
            await using var db = Factory.NewDbContext();
            return await db.Cities.Where(c => c.Name == name).Select(c => c.Id).SingleAsync();
        }

        // posts a ride and publishes it, through the API like the frontend does
        protected async Task<Guid> CreateActiveRideAsync(TestUser driver, string from = "Skopje", string to = "Ohrid",
            DateTime? departureUtc = null, int seats = 3, decimal price = 450)
        {
            var create = await driver.Client.PostAsJsonAsync("/api/rides/create", new
            {
                fromCityId = await CityId(from),
                toCityId = await CityId(to),
                departureTime = departureUtc ?? DateTime.UtcNow.AddDays(2),
                availableSeats = seats,
                pricePerSeat = price,
                carMake = "Volkswagen",
                carModel = "Golf",
                carYear = 2019,
                licensePlate = "SK 1234 AB",
                carColor = "Gray"
            });
            await EnsureSuccess(create);
            var rideId = await create.Content.ReadFromJsonAsync<Guid>();

            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{rideId}/activate", null));
            return rideId;
        }

        // a passenger requests a seat and the driver accepts it
        protected async Task<Guid> JoinRideAsync(TestUser passenger, TestUser driver, Guid rideId)
        {
            await EnsureSuccess(await passenger.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));
            var requestId = await RequestIdAsync(rideId, passenger.Id);
            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/riderequests/accept", new { rideRequestId = requestId }));
            return requestId;
        }

        protected async Task<Guid> RequestIdAsync(Guid rideId, Guid passengerId)
        {
            await using var db = Factory.NewDbContext();
            return await db.RideRequests.Where(r => r.RideId == rideId && r.PassengerId == passengerId).Select(r => r.Id).SingleAsync();
        }

        // the notifications a user has, newest first, straight from the database
        protected async Task<List<RideVasil.Domain.Models.Notification>> NotificationsOf(Guid userId)
        {
            await using var db = Factory.NewDbContext();
            return await db.Notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToListAsync();
        }

        // moves a ride's departure (rides can't be created in the past through the API)
        protected async Task SetDepartureAsync(Guid rideId, DateTime departureUtc)
        {
            await using var db = Factory.NewDbContext();
            await db.Rides.Where(r => r.Id == rideId).ExecuteUpdateAsync(s => s.SetProperty(r => r.DepartureTime, departureUtc));
        }

        protected async Task CompleteRideAsync(TestUser driver, Guid rideId) =>
            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{rideId}/complete", null));

        // calls an app service directly, e.g. what a background job would run
        protected async Task<T> WithService<TService, T>(Func<TService, Task<T>> action) where TService : notnull
        {
            using var scope = App.Services.CreateScope();
            return await action(scope.ServiceProvider.GetRequiredService<TService>());
        }

        protected static async Task<JsonElement> Json(HttpResponseMessage response) =>
            await response.Content.ReadFromJsonAsync<JsonElement>();

        protected static async Task<string> Message(HttpResponseMessage response) =>
            (await Json(response)).GetProperty("message").GetString()!;

        // like EnsureSuccessStatusCode, but the failure shows the app's error message
        protected static async Task EnsureSuccess(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
                throw new Xunit.Sdk.XunitException(
                    $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery} returned " +
                    $"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }
    }
}
