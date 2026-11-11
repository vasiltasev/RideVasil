using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // Profile pictures (upload, serving, replacing), passwords (change, forgot/reset by email)
    // and closing your own account.
    public class ProfileAndPasswordTests : IntegrationTest
    {
        public ProfileAndPasswordTests(ApiFactory factory) : base(factory) { }

        // the first bytes of a real PNG file: the app checks the file's content, not its name
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52 };

        private static MultipartFormDataContent Upload(byte[] bytes, string fileName)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return new MultipartFormDataContent { { file, "file", fileName } };
        }

        // ------------------------------------------------------------------ profile pictures

        [Fact]
        public async Task An_uploaded_picture_is_served_safely_and_replacing_it_removes_the_old_file()
        {
            var ana = await RegisterAsync();

            var first = await Json(await ana.Client.PostAsync("/api/users/upload-profile-picture", Upload(Png, "me.png")));
            var firstUrl = first.GetProperty("profilePictureUrl").GetString()!;

            var served = await ana.Client.GetAsync(firstUrl);
            Assert.Equal(HttpStatusCode.OK, served.StatusCode);
            Assert.Equal(Png, await served.Content.ReadAsByteArrayAsync());
            // stops browsers from "guessing" the file is HTML or a script
            Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal(firstUrl, (await Json(await ana.Client.GetAsync("/api/users/me"))).GetProperty("profilePictureUrl").GetString());

            var second = await Json(await ana.Client.PostAsync("/api/users/upload-profile-picture", Upload(Png, "new.png")));
            Assert.NotEqual(firstUrl, second.GetProperty("profilePictureUrl").GetString());
            Assert.False(File.Exists(Path.Combine(Factory.UploadsPath, Path.GetFileName(firstUrl))));
        }

        [Fact]
        public async Task A_file_that_isnt_an_image_is_refused_whatever_its_name()
        {
            var ana = await RegisterAsync();

            var response = await ana.Client.PostAsync("/api/users/upload-profile-picture",
                Upload("<script>alert(1)</script>"u8.ToArray(), "cat.png"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("Please upload a JPG, PNG or WEBP image", await Message(response));
            Assert.False(Directory.Exists(Factory.UploadsPath) && Directory.EnumerateFiles(Factory.UploadsPath).Any(f => File.ReadAllText(f).Contains("<script>")));
        }

        // ------------------------------------------------------------------ passwords

        [Fact]
        public async Task Changing_the_password_needs_the_current_one()
        {
            var ana = await RegisterAsync();

            var wrong = await ana.Client.PutAsJsonAsync("/api/users/change-password", new { currentPassword = "nope", newPassword = "NewSecret456" });
            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

            await EnsureSuccess(await ana.Client.PutAsJsonAsync("/api/users/change-password", new { currentPassword = Password, newPassword = "NewSecret456" }));

            Assert.Equal(HttpStatusCode.Unauthorized, (await NewClient().PostAsJsonAsync("/api/users/login", new { email = ana.Email, password = Password })).StatusCode);
            await LoginAsync(ana.Email, "NewSecret456");
        }

        [Fact]
        public async Task Forgot_password_emails_a_link_that_sets_a_new_password_once()
        {
            var ana = await RegisterAsync();
            var client = NewClient();

            await EnsureSuccess(await client.PostAsJsonAsync("/api/users/forgot-password", new { email = ana.Email }));
            var mail = await Factory.Emails.WaitForAsync(ana.Email, "Reset your Ride Fixer password");

            await EnsureSuccess(await client.PostAsJsonAsync("/api/users/reset-password", new { token = mail.Token, newPassword = "NewSecret456" }));

            await LoginAsync(ana.Email, "NewSecret456");
            // the old sessions are ended, and the link can't be used again
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/users/refresh", new { refreshToken = ana.RefreshToken })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/users/reset-password", new { token = mail.Token, newPassword = "Another789" })).StatusCode);
        }

        [Fact]
        public async Task Forgot_password_gives_the_same_answer_for_unknown_emails()
        {
            var known = await RegisterAsync();
            var client = NewClient();

            var forKnown = await client.PostAsJsonAsync("/api/users/forgot-password", new { email = known.Email });
            var forUnknown = await client.PostAsJsonAsync("/api/users/forgot-password", new { email = "nobody@example.com" });

            Assert.Equal(HttpStatusCode.OK, forUnknown.StatusCode);
            Assert.Equal(await Message(forKnown), await Message(forUnknown));
            await Factory.Emails.WaitForAsync(known.Email, "Reset");
            await Assert.ThrowsAsync<TimeoutException>(() => Factory.Emails.WaitForAsync("nobody@example.com", "Reset"));
        }

        // ------------------------------------------------------------------ closing an account

        [Fact]
        public async Task Closing_an_account_cancels_its_rides_anonymises_it_and_frees_the_email()
        {
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);

            var wrong = await driver.Client.PostAsJsonAsync("/api/users/delete-account", new { password = "nope" });
            Assert.Equal("Password is incorrect", await Message(wrong));

            await EnsureSuccess(await driver.Client.PostAsJsonAsync("/api/users/delete-account", new { password = Password }));

            await using (var db = Factory.NewDbContext())
            {
                var user = await db.Users.SingleAsync(u => u.Id == driver.Id);
                Assert.True(user.IsDeleted);
                Assert.Equal("Deleted", user.Name);
                Assert.Equal(3, (int)(await db.Rides.SingleAsync(r => r.Id == rideId)).Status);   // Cancelled
            }
            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RideCancelled");

            // the old email can be used for a new account
            await EnsureSuccess(await NewClient().PostAsJsonAsync("/api/users/register", Registration("Marko", driver.Email)));
        }
    }
}
