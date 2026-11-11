using System.Net;
using System.Net.Http.Json;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Helpers;

namespace RideVasil.IntegrationTests.Tests
{
    // The account flows end to end: register, confirm the email from the email's link, log in,
    // refresh the login token, log out, and the login rate limit.
    public class AccountFlowTests : IntegrationTest
    {
        public AccountFlowTests(ApiFactory factory) : base(factory) { }

        [Fact]
        public async Task Register_then_confirm_the_email_with_the_link_from_the_email()
        {
            var client = NewClient();
            const string email = "ana@example.com";

            await EnsureSuccess(await client.PostAsJsonAsync("/api/users/register", Registration("Ana", email)));

            // the real AccountEmailService sent the email; our fake sender caught it
            var mail = await Factory.Emails.WaitForAsync(email, "Confirm your email");
            Assert.NotEmpty(mail.Token);

            var user = await LoginAsync(email, Password, client);
            Assert.False((await Json(await user.Client.GetAsync("/api/users/me"))).GetProperty("emailConfirmed").GetBoolean());

            await EnsureSuccess(await client.PostAsJsonAsync("/api/users/confirm-email", new { token = mail.Token }));

            Assert.True((await Json(await user.Client.GetAsync("/api/users/me"))).GetProperty("emailConfirmed").GetBoolean());

            // a link works only once
            var again = await client.PostAsJsonAsync("/api/users/confirm-email", new { token = mail.Token });
            Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        }

        [Fact]
        public async Task The_same_email_cant_register_twice_even_in_other_letters()
        {
            var client = NewClient();
            await EnsureSuccess(await client.PostAsJsonAsync("/api/users/register", Registration("Ana", "ana@example.com")));

            var second = await client.PostAsJsonAsync("/api/users/register", Registration("Ana", "ANA@Example.com"));

            Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
            Assert.Equal("User already exists", await Message(second));
        }

        [Fact]
        public async Task An_unconfirmed_email_can_log_in_but_cant_post_a_ride()
        {
            var user = await RegisterAsync("Marko", confirmed: false);

            var response = await user.Client.PostAsJsonAsync("/api/rides/create", new
            {
                fromCityId = await CityId("Skopje"), toCityId = await CityId("Ohrid"),
                departureTime = DateTime.UtcNow.AddDays(1), availableSeats = 3, pricePerSeat = 450,
                carMake = "Volkswagen", carModel = "Golf", carYear = 2019, licensePlate = "SK 1234 AB", carColor = "Gray"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(EmailConfirmation.Required, await Message(response));
        }

        [Theory]
        [InlineData("wrong-password")]
        [InlineData(null)]          // unknown email
        public async Task A_wrong_password_and_an_unknown_email_get_the_same_answer(string? password)
        {
            var user = await RegisterAsync();
            var email = password == null ? "nobody@example.com" : user.Email;

            var response = await NewClient().PostAsJsonAsync("/api/users/login", new { email, password = password ?? Password });

            // the same answer for both, so nobody can find out which emails have an account
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains("Invalid credentials", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task A_refresh_token_works_once_and_logout_ends_the_session()
        {
            var user = await RegisterAsync();
            var client = NewClient();

            var refreshed = await client.PostAsJsonAsync("/api/users/refresh", new { refreshToken = user.RefreshToken });
            await EnsureSuccess(refreshed);
            var newRefreshToken = (await Json(refreshed)).GetProperty("refreshToken").GetString();
            Assert.NotEqual(user.RefreshToken, newRefreshToken);

            // the old one was used up (if a thief replays it, it doesn't work)
            var replay = await client.PostAsJsonAsync("/api/users/refresh", new { refreshToken = user.RefreshToken });
            Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

            // after logout the new one stops working too
            await EnsureSuccess(await client.PostAsJsonAsync("/api/users/logout", new { refreshToken = newRefreshToken }));
            var afterLogout = await client.PostAsJsonAsync("/api/users/refresh", new { refreshToken = newRefreshToken });
            Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
        }

        [Fact]
        public async Task The_sixth_login_attempt_in_a_minute_from_one_address_is_blocked()
        {
            var user = await RegisterAsync();
            var attacker = NewClient();     // one IP address

            for (var i = 0; i < 5; i++)
                Assert.Equal(HttpStatusCode.Unauthorized,
                    (await attacker.PostAsJsonAsync("/api/users/login", new { email = user.Email, password = "guess" + i })).StatusCode);

            var sixth = await attacker.PostAsJsonAsync("/api/users/login", new { email = user.Email, password = Password });

            Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
            Assert.Equal("Too many login attempts. Please wait a minute and try again.", await Message(sixth));

            // someone else, from another address, can still log in
            var other = await NewClient().PostAsJsonAsync("/api/users/login", new { email = user.Email, password = Password });
            Assert.Equal(HttpStatusCode.OK, other.StatusCode);
        }
    }
}
