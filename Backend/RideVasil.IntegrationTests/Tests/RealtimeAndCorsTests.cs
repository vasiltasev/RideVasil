using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // Live updates through SignalR (/hubs/ride) and the CORS rules for the frontend.
    //
    // The test connects to the hub like the browser does: with the login token in the
    // "access_token" query string. Long polling over the in-memory test server is used,
    // because the test server has no real network sockets.
    public class RealtimeAndCorsTests : IntegrationTest
    {
        public RealtimeAndCorsTests(ApiFactory factory) : base(factory) { }

        // a live connection for a user, collecting every event it receives
        private sealed class LiveUser : IAsyncDisposable
        {
            public HubConnection Connection { get; }
            public ConcurrentQueue<(string Event, string Body)> Events { get; } = new();

            public LiveUser(HubConnection connection)
            {
                Connection = connection;
                Connection.On<JsonElement>("MessageCreated", m => Events.Enqueue(("MessageCreated", m.GetRawText())));
                Connection.On<JsonElement>("MessageDeleted", m => Events.Enqueue(("MessageDeleted", m.GetRawText())));
                Connection.On("NotificationsChanged", () => Events.Enqueue(("NotificationsChanged", "")));
            }

            public async Task<string> WaitForAsync(string name)
            {
                for (var i = 0; i < 100; i++)
                {
                    var hit = Events.FirstOrDefault(e => e.Event == name);
                    if (hit.Event != null)
                        return hit.Body;
                    await Task.Delay(50);
                }
                throw new TimeoutException($"No {name} event arrived");
            }

            public ValueTask DisposeAsync() => Connection.DisposeAsync();
        }

        private async Task<LiveUser> ConnectAsync(string? token)
        {
            var connection = new HubConnectionBuilder()
                .WithUrl(new Uri(Factory.Server.BaseAddress, "hubs/ride"), options =>
                {
                    options.Transports = HttpTransportType.LongPolling;
                    options.HttpMessageHandlerFactory = _ => Factory.Server.CreateHandler();
                    options.AccessTokenProvider = () => Task.FromResult(token);
                })
                .Build();
            var live = new LiveUser(connection);
            await connection.StartAsync();
            return live;
        }

        private static string TokenOf(TestUser user) => user.Client.DefaultRequestHeaders.Authorization!.Parameter!;

        [Fact]
        public async Task A_chat_message_arrives_live_for_people_on_the_ride_only()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var stranger = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await using var anaLive = await ConnectAsync(TokenOf(ana));
            await using var strangerLive = await ConnectAsync(TokenOf(stranger));

            await EnsureSuccess(await driver.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "Leaving in 10 minutes" }));

            var message = await anaLive.WaitForAsync("MessageCreated");
            Assert.Contains("Leaving in 10 minutes", message);
            await Task.Delay(500);
            Assert.DoesNotContain(strangerLive.Events, e => e.Event == "MessageCreated");
        }

        [Fact]
        public async Task The_bell_updates_live_when_a_request_is_accepted()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId }));
            await using var anaLive = await ConnectAsync(TokenOf(ana));

            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/riderequests/accept", new { rideRequestId = await RequestIdAsync(rideId, ana.Id) }));

            await anaLive.WaitForAsync("NotificationsChanged");
        }

        [Fact]
        public async Task A_message_deleted_by_an_admin_disappears_live()
        {
            var admin = await CreateAdminAsync();
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "spam" }));
            var messageId = (await Json(await driver.Client.GetAsync($"/api/rides/{rideId}/messages")))[0].GetProperty("id").GetGuid();
            await using var driverLive = await ConnectAsync(TokenOf(driver));

            await EnsureSuccess(await admin.Client.DeleteAsync($"/api/admin/messages/{messageId}"));

            Assert.Contains(messageId.ToString(), await driverLive.WaitForAsync("MessageDeleted"));
        }

        [Fact]
        public async Task The_live_channel_needs_a_valid_login()
        {
            await Assert.ThrowsAnyAsync<Exception>(() => ConnectAsync(null));
            await Assert.ThrowsAnyAsync<Exception>(() => ConnectAsync("not-a-real-token"));
        }

        // ------------------------------------------------------------------ CORS

        // The browser asks first ("preflight") whether a website may call the API. Only the
        // frontend's addresses get a yes; any other website's JavaScript is refused by the browser.
        private async Task<HttpResponseMessage> Preflight(string origin)
        {
            var request = new HttpRequestMessage(HttpMethod.Options, "/api/rides/search");
            request.Headers.Add("Origin", origin);
            request.Headers.Add("Access-Control-Request-Method", "GET");
            request.Headers.Add("Access-Control-Request-Headers", "authorization");
            return await NewClient().SendAsync(request);
        }

        [Fact]
        public async Task The_frontend_address_may_call_the_api()
        {
            var response = await Preflight("http://localhost:5173");

            Assert.Equal("http://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
            Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        }

        [Fact]
        public async Task Other_websites_may_not_call_the_api()
        {
            var response = await Preflight("https://evil.example");

            Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        }
    }
}
