using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // Who may call what. These rules live in attributes ([Authorize], roles) and in Program.cs
    // (the per-request account check), so only a real HTTP request can prove them.
    //   401 Unauthorized = "who are you?" (no valid login)
    //   403 Forbidden    = "I know who you are, but you may not do this"
    public class AuthorizationTests : IntegrationTest
    {
        public AuthorizationTests(ApiFactory factory) : base(factory) { }

        [Theory]
        [InlineData("GET", "/api/users/me")]
        [InlineData("GET", "/api/rides/my")]
        [InlineData("GET", "/api/rides/search?fromCityId=1&toCityId=2")]
        [InlineData("POST", "/api/rides/create")]
        [InlineData("GET", "/api/ride-alerts")]
        [InlineData("GET", "/api/admin/stats")]
        public async Task Without_a_login_token_the_answer_is_401(string method, string url)
        {
            var response = await NewClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Theory]
        [InlineData("/api/admin/stats")]
        [InlineData("/api/admin/users")]
        [InlineData("/api/admin/reports")]
        [InlineData("/api/admin/audit-log")]
        public async Task A_normal_user_cant_open_the_admin_panel(string url)
        {
            var user = await RegisterAsync();

            Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.GetAsync(url)).StatusCode);
        }

        [Fact]
        public async Task An_admin_uses_the_admin_panel_but_cant_act_as_a_rider()
        {
            var admin = await CreateAdminAsync();

            Assert.Equal(HttpStatusCode.OK, (await admin.Client.GetAsync("/api/admin/stats")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.Client.GetAsync("/api/users/me")).StatusCode);        // any account
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.Client.GetAsync("/api/rides/my")).StatusCode); // riders only
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.Client.GetAsync("/api/ride-alerts")).StatusCode);
        }

        [Fact]
        public async Task A_suspended_user_is_locked_out_at_once_even_with_a_valid_token()
        {
            var user = await RegisterAsync();
            var admin = await CreateAdminAsync();
            Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/rides/my")).StatusCode);

            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/users/{user.Id}/suspend", new { reason = "spam", days = 3 }));

            // the token itself is still valid for an hour, but every request checks the account
            Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.GetAsync("/api/rides/my")).StatusCode);
        }

        [Fact]
        public async Task A_closed_account_is_locked_out_at_once()
        {
            var user = await RegisterAsync();

            await EnsureSuccess(await user.Client.PostAsJsonAsync("/api/users/delete-account", new { password = Password }));

            Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.GetAsync("/api/users/me")).StatusCode);
        }

        [Fact]
        public async Task A_token_signed_with_another_key_is_rejected()
        {
            var user = await RegisterAsync();

            // the same claims as a real token, but signed with a key the server doesn't know
            var forged = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
                issuer: "RideVasilAPI", audience: "RideVasilClient",
                claims: new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()) },
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes("an-attackers-own-key-that-is-long-enough-123456")),
                    SecurityAlgorithms.HmacSha256)));

            var client = NewClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);

            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me")).StatusCode);
        }

        [Fact]
        public async Task Only_the_driver_sees_the_requests_for_a_ride()
        {
            var driver = await RegisterAsync("Marko");
            var other = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver);

            Assert.Equal(HttpStatusCode.OK, (await driver.Client.GetAsync($"/api/riderequests/ride/{rideId}")).StatusCode);

            var response = await other.Client.GetAsync($"/api/riderequests/ride/{rideId}");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("Not your ride", await Message(response));
        }

        [Fact]
        public async Task Only_people_on_the_ride_can_read_its_chat()
        {
            var driver = await RegisterAsync("Marko");
            var passenger = await RegisterAsync("Ana");
            var stranger = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(passenger, driver, rideId);
            await EnsureSuccess(await driver.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "Meet at the bus station" }));

            var asPassenger = await Json(await passenger.Client.GetAsync($"/api/rides/{rideId}/messages"));
            Assert.Equal("Meet at the bus station", asPassenger[0].GetProperty("text").GetString());

            Assert.Equal(HttpStatusCode.Forbidden, (await stranger.Client.GetAsync($"/api/rides/{rideId}/messages")).StatusCode);
        }
    }
}
