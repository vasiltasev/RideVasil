using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RideVasil.Domain.Enums;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Demo;
using RideVasil.Services.Interfaces;
using RideVasil.Web.Background;

namespace RideVasil.IntegrationTests.Tests
{
    // The demo for visitors, with Demo:Enabled = true. The app of each test starts after the database
    // was emptied, so the demo data in it was made by the check in Program.cs at startup.
    public class DemoTests : IntegrationTest
    {
        private readonly WebApplicationFactory<Program> _app;

        public DemoTests(ApiFactory factory) : base(factory)
        {
            _app = factory.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Demo:Enabled", "true");

                // like the other jobs, it would change data in the middle of a test
                builder.ConfigureTestServices(services => services.Remove(
                    services.Single(s => s.ServiceType == typeof(IHostedService) && s.ImplementationType == typeof(DemoDataService))));
            });
        }

        protected override WebApplicationFactory<Program> App => _app;

        private async Task<HttpClient> DemoClientAsync(string account)
        {
            var client = NewClient();
            var response = await client.PostAsJsonAsync("/api/demo/login", new { account });
            await EnsureSuccess(response);
            var token = (await Json(response)).GetProperty("token").GetString();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        // pretends the demo data was made two days ago
        private async Task MakeOldAsync()
        {
            await using var db = Factory.NewDbContext();
            await db.Rides.Where(r => DemoPeople.HostIds.Contains(r.DriverId))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.CreatedAt, r => r.CreatedAt.AddDays(-2)));
        }

        private Task<bool> RefreshAsync() => WithService<IDemoService, bool>(s => s.RefreshIfNeededAsync());

        [Fact]
        public async Task Every_route_shown_to_visitors_has_rides_in_the_search()
        {
            var visitor = await RegisterAsync("Vesna");
            var info = await Json(await NewClient().GetAsync("/api/demo"));

            Assert.True(info.GetProperty("enabled").GetBoolean());
            Assert.Equal(6, info.GetProperty("routes").GetArrayLength());

            foreach (var route in info.GetProperty("routes").EnumerateArray())
            {
                var url = $"/api/rides/search?FromCityId={route.GetProperty("fromCityId")}&ToCityId={route.GetProperty("toCityId")}";
                var rides = await Json(await visitor.Client.GetAsync(url));
                Assert.Equal(10, rides.GetArrayLength());   // a full first page
            }
        }

        [Fact]
        public async Task Ana_and_marko_share_a_ride_a_chat_and_an_open_request()
        {
            var ana = await DemoClientAsync("ana");
            var marko = await DemoClientAsync("marko");
            Guid sharedRide, request;
            await using (var db = Factory.NewDbContext())
            {
                sharedRide = await db.Rides.Where(r => r.DriverId == DemoPeople.Ana.Id && r.Status == RideStatus.Active).Select(r => r.Id).SingleAsync();
                request = await db.RideRequests.Where(r => r.PassengerId == DemoPeople.Ana.Id && r.Status == RideRequestStatus.Pending).Select(r => r.Id).SingleAsync();
            }

            // both can write in the chat, and Marko can accept Ana
            await EnsureSuccess(await ana.PostAsJsonAsync($"/api/rides/{sharedRide}/messages", new { text = "Hello from Ana" }));
            await EnsureSuccess(await marko.PostAsJsonAsync($"/api/rides/{sharedRide}/messages", new { text = "Hello from Marko" }));
            var chat = await Json(await marko.GetAsync($"/api/rides/{sharedRide}/messages"));
            Assert.Equal(7, chat.GetArrayLength());

            await EnsureSuccess(await marko.PostAsJsonAsync("/api/riderequests/accept", new { rideRequestId = request }));
            Assert.Contains(await NotificationsOf(DemoPeople.Ana.Id), n => n.Type == "RequestAccepted");
        }

        [Fact]
        public async Task A_visitors_request_is_accepted_by_the_made_up_driver_but_not_for_ana()
        {
            var visitor = await RegisterAsync("Vesna");
            Guid hostRide, anasRide;
            await using (var db = Factory.NewDbContext())
            {
                hostRide = await db.Rides.Where(r => DemoPeople.HostIds.Contains(r.DriverId) && r.Status == RideStatus.Active && r.AvailableSeats == 2).Select(r => r.Id).FirstAsync();
                anasRide = await db.Rides.Where(r => r.DriverId == DemoPeople.Ana.Id && r.Status == RideStatus.Active).Select(r => r.Id).SingleAsync();
            }
            await EnsureSuccess(await visitor.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId = hostRide }));
            await EnsureSuccess(await visitor.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId = anasRide }));

            // not before the time is up
            Assert.Equal(0, await WithService<IDemoService, int>(s => s.AcceptWaitingRequestsAsync(TimeSpan.FromMinutes(1))));
            Assert.Equal(1, await WithService<IDemoService, int>(s => s.AcceptWaitingRequestsAsync(TimeSpan.Zero)));

            await using var check = Factory.NewDbContext();
            Assert.Equal(RideRequestStatus.Accepted, (await check.RideRequests.SingleAsync(r => r.RideId == hostRide && r.PassengerId == visitor.Id)).Status);
            Assert.Equal(1, (await check.Rides.SingleAsync(r => r.Id == hostRide)).AvailableSeats);
            Assert.Equal(RideRequestStatus.Pending, (await check.RideRequests.SingleAsync(r => r.RideId == anasRide && r.PassengerId == visitor.Id)).Status);
            Assert.Contains(await NotificationsOf(visitor.Id), n => n.Type == "RequestAccepted");
        }

        [Fact]
        public async Task The_shared_accounts_cannot_be_broken_for_the_next_visitor()
        {
            var ana = await DemoClientAsync("ana");

            var picture = new MultipartFormDataContent { { new ByteArrayContent(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }), "file", "me.png" } };
            Assert.Equal(HttpStatusCode.Forbidden, (await ana.PostAsync("/api/users/upload-profile-picture", picture)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await ana.PostAsJsonAsync("/api/users/delete-account", new { password = "guess1234" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await ana.PutAsJsonAsync("/api/users/change-password", new { currentPassword = "guess1234", newPassword = "Another123" })).StatusCode);
        }

        [Fact]
        public async Task The_daily_refresh_replaces_demo_data_and_keeps_real_users_rides()
        {
            // up to date already: nothing to do
            Assert.False(await RefreshAsync());

            var ana = await DemoClientAsync("ana");
            var driver = await RegisterAsync("Vesna");
            var realRide = await CreateActiveRideAsync(driver, seats: 3);

            // Ana joins the real ride; the real user asks for a seat on Ana's ride
            await EnsureSuccess(await ana.PostAsJsonAsync("/api/riderequests/request", new { rideId = realRide }));
            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/riderequests/accept",
                new { rideRequestId = await RequestIdAsync(realRide, DemoPeople.Ana.Id) }));
            Guid oldRide;
            int rideCount;
            await using (var db = Factory.NewDbContext())
            {
                oldRide = await db.Rides.Where(r => r.DriverId == DemoPeople.Ana.Id && r.Status == RideStatus.Active).Select(r => r.Id).SingleAsync();
                rideCount = await db.Rides.CountAsync(r => r.DriverId == DemoPeople.Ana.Id || r.DriverId == DemoPeople.Marko.Id);
                Assert.Equal(2, (await db.Rides.SingleAsync(r => r.Id == realRide)).AvailableSeats);
            }
            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId = oldRide }));

            await MakeOldAsync();
            Assert.True(await RefreshAsync());
            Assert.False(await RefreshAsync());

            await using var check = Factory.NewDbContext();
            Assert.False(await check.Rides.AnyAsync(r => r.Id == oldRide));
            Assert.Equal(rideCount, await check.Rides.CountAsync(r => r.DriverId == DemoPeople.Ana.Id || r.DriverId == DemoPeople.Marko.Id));
            Assert.Equal(DemoPeople.All.Count, await check.Users.CountAsync(u => u.Email.EndsWith(".demo@ridefixer.example")));
            // the real ride is still there and got Ana's seat back
            var ride = await check.Rides.SingleAsync(r => r.Id == realRide);
            Assert.Equal(RideStatus.Active, ride.Status);
            Assert.Equal(3, ride.AvailableSeats);
            // Ana's login from before the refresh still works
            await EnsureSuccess(await ana.GetAsync("/api/users/me"));
        }

        [Fact]
        public async Task Two_refreshes_at_the_same_moment_write_the_data_once()
        {
            await RefreshAsync();   // starts the app
            await MakeOldAsync();

            var results = await Task.WhenAll(RefreshAsync(), RefreshAsync());

            Assert.Single(results, refreshed => refreshed);
        }

        [Fact]
        public async Task Switched_off_there_is_no_demo()
        {
            var client = Factory.CreateClient();

            Assert.False((await Json(await client.GetAsync("/api/demo"))).GetProperty("enabled").GetBoolean());
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/demo/login", new { account = "ana" })).StatusCode);
        }
    }
}
