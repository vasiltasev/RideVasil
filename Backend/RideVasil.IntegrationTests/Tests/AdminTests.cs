using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Interfaces;

namespace RideVasil.IntegrationTests.Tests
{
    // The admin panel through the real API: statistics, users, suspensions, messages, rides,
    // reports and admin accounts. Every action must also leave a line in the audit log.
    public class AdminTests : IntegrationTest
    {
        public AdminTests(ApiFactory factory) : base(factory) { }

        private async Task<bool> Audited(string action, Guid? targetId = null)
        {
            await using var db = Factory.NewDbContext();
            return await db.AdminAuditLogs.AnyAsync(l => l.Action == action && (targetId == null || l.TargetId == targetId));
        }

        [Fact]
        public async Task The_statistics_count_the_real_data()
        {
            var admin = await CreateAdminAsync();
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            var full = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, full);
            await EnsureSuccess(await bojan.Client.PostAsJsonAsync("/api/riderequests/request", new { rideId = full }));
            var done = await CreateActiveRideAsync(driver, to: "Bitola");
            await CompleteRideAsync(driver, done);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync($"/api/rides/{full}/messages", new { text = "Hi" }));

            var stats = await Json(await admin.Client.GetAsync("/api/admin/stats"));

            Assert.Equal(3, stats.GetProperty("users").GetInt32());            // admins aren't counted
            Assert.Equal(1, stats.GetProperty("activeRides").GetInt32());
            Assert.Equal(1, stats.GetProperty("completedRides").GetInt32());
            Assert.Equal(1, stats.GetProperty("pendingRequests").GetInt32());
            Assert.Equal(1, stats.GetProperty("acceptedRequests").GetInt32());
            Assert.Equal(1, stats.GetProperty("messages").GetInt32());
        }

        [Fact]
        public async Task The_user_list_searches_filters_and_pages()
        {
            var admin = await CreateAdminAsync();
            await RegisterAsync("Ana");
            await RegisterAsync("Anastasija");
            var bojan = await RegisterAsync("Bojan");
            await using (var db = Factory.NewDbContext())
                await db.Users.Where(u => u.Id == bojan.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsSuspended, true));

            var search = await Json(await admin.Client.GetAsync("/api/admin/users?search=ana"));
            Assert.Equal(2, search.GetProperty("total").GetInt32());

            var suspended = await Json(await admin.Client.GetAsync("/api/admin/users?status=suspended"));
            Assert.Equal(bojan.Id, Assert.Single(suspended.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());

            var page = await Json(await admin.Client.GetAsync("/api/admin/users?page=2&pageSize=2"));
            Assert.Equal(3, page.GetProperty("total").GetInt32());
            Assert.Equal(1, page.GetProperty("items").GetArrayLength());
        }

        [Fact]
        public async Task A_suspended_user_is_told_until_when_at_login_and_can_return_after_unsuspend()
        {
            var admin = await CreateAdminAsync();
            var ana = await RegisterAsync();

            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/users/{ana.Id}/suspend", new { reason = "no-shows", days = 3 }));

            var login = await NewClient().PostAsJsonAsync("/api/users/login", new { email = ana.Email, password = Password });
            Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
            Assert.StartsWith("This account is suspended until ", await Message(login));
            Assert.True(await Audited("SuspendUser", ana.Id));

            await EnsureSuccess(await admin.Client.PostAsync($"/api/admin/users/{ana.Id}/unsuspend", null));
            await LoginAsync(ana.Email, Password);
            Assert.True(await Audited("UnsuspendUser", ana.Id));
        }

        [Fact]
        public async Task An_ended_suspension_is_lifted_at_login_or_by_the_background_job()
        {
            var admin = await CreateAdminAsync();
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            foreach (var user in new[] { ana, bojan })
                await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/users/{user.Id}/suspend", new { days = 1 }));
            // the day has passed
            await using (var db = Factory.NewDbContext())
                await db.Users.Where(u => u.IsSuspended).ExecuteUpdateAsync(s => s.SetProperty(u => u.SuspendedUntil, DateTime.UtcNow.AddMinutes(-1)));

            // Ana simply logs in: the login itself lifts it
            await LoginAsync(ana.Email, Password);

            // for Bojan, the job that runs every few minutes lifts it, tells him and writes the audit log
            var lifted = await WithService<IAdminService, int>(s => s.LiftExpiredSuspensionsAsync());
            Assert.Equal(1, lifted);
            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "AccountReactivated");
            Assert.True(await Audited("SuspensionEnded", bojan.Id));
            await LoginAsync(bojan.Email, Password);
        }

        [Fact]
        public async Task A_message_from_the_admin_reaches_the_bell_and_the_inbox()
        {
            var admin = await CreateAdminAsync();
            var ana = await RegisterAsync();

            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/users/{ana.Id}/message", new { message = "Please be on time.", link = "/help-safety" }));

            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "AdminMessage" && n.Message.Contains("Please be on time."));
            var mail = await Factory.Emails.WaitForAsync(ana.Email, "A message from Ride Fixer");
            Assert.Contains("/help-safety", mail.Text);
            Assert.True(await Audited("MessageUser", ana.Id));
        }

        [Fact]
        public async Task An_announcement_reaches_every_active_user()
        {
            var admin = await CreateAdminAsync();
            var users = new[] { await RegisterAsync("Ana"), await RegisterAsync("Bojan"), await RegisterAsync("Cveta") };

            var response = await Json(await admin.Client.PostAsJsonAsync("/api/admin/announcements", new { message = "Maintenance on Sunday 02:00-03:00" }));

            Assert.Equal(3, response.GetProperty("recipients").GetInt32());
            foreach (var user in users)
                Assert.Contains(await NotificationsOf(user.Id), n => n.Type == "Announcement");
        }

        [Fact]
        public async Task Editing_a_user_and_resetting_their_password()
        {
            var admin = await CreateAdminAsync();
            var ana = await RegisterAsync();

            await EnsureSuccess(await admin.Client.PutAsJsonAsync($"/api/admin/users/{ana.Id}", new
            {
                name = "Marija", lastName = "Petrova", phone = "071 999 888", gender = (int)Gender.Female, dateOfBirth = "1995-05-20"
            }));
            var detail = await Json(await admin.Client.GetAsync($"/api/admin/users/{ana.Id}"));
            Assert.Equal("Marija", detail.GetProperty("name").GetString());
            Assert.True(await Audited("EditUser", ana.Id));

            var reset = await Json(await admin.Client.PostAsync($"/api/admin/users/{ana.Id}/reset-password", null));
            var temporary = reset.GetProperty("temporaryPassword").GetString()!;

            Assert.Equal(HttpStatusCode.Unauthorized, (await NewClient().PostAsJsonAsync("/api/users/login", new { email = ana.Email, password = Password })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await NewClient().PostAsJsonAsync("/api/users/refresh", new { refreshToken = ana.RefreshToken })).StatusCode);
            await LoginAsync(ana.Email, temporary);
        }

        [Fact]
        public async Task Deleting_a_user_cancels_their_rides_and_anonymises_them()
        {
            var admin = await CreateAdminAsync();
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);

            await EnsureSuccess(await admin.Client.DeleteAsync($"/api/admin/users/{driver.Id}?reason=fake%20profile"));

            await using var db = Factory.NewDbContext();
            var deleted = await db.Users.SingleAsync(u => u.Id == driver.Id);
            Assert.True(deleted.IsDeleted);
            Assert.Equal("Deleted", deleted.Name);
            Assert.Equal(RideStatus.Cancelled, (await db.Rides.SingleAsync(r => r.Id == rideId)).Status);
            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RideCancelled");
            Assert.True(await Audited("DeleteUser", driver.Id));
            Assert.Equal(HttpStatusCode.Unauthorized, (await driver.Client.GetAsync("/api/users/me")).StatusCode);
        }

        [Fact]
        public async Task Admins_cancel_rides_remove_passengers_and_delete_messages_and_reviews()
        {
            var admin = await CreateAdminAsync();
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var bojan = await RegisterAsync("Bojan");
            var rideId = await CreateActiveRideAsync(driver, seats: 2);
            var anaRequest = await JoinRideAsync(ana, driver, rideId);
            await JoinRideAsync(bojan, driver, rideId);

            // remove one passenger: the seat comes back
            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/rides/{rideId}/requests/{anaRequest}/remove", new { reason = "rude" }));
            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "RemovedFromRide");
            await using (var db = Factory.NewDbContext())
                Assert.Equal(1, await db.Rides.Where(r => r.Id == rideId).Select(r => r.AvailableSeats).SingleAsync());

            // delete a chat message
            await EnsureSuccess(await bojan.Client.PostAsJsonAsync($"/api/rides/{rideId}/messages", new { text = "call me at 070..." }));
            Guid messageId;
            await using (var db = Factory.NewDbContext())
                messageId = await db.RideMessages.Select(m => m.Id).SingleAsync();
            await EnsureSuccess(await admin.Client.DeleteAsync($"/api/admin/messages/{messageId}"));
            Assert.Equal(0, (await Json(await driver.Client.GetAsync($"/api/rides/{rideId}/messages"))).GetArrayLength());

            // cancel the ride
            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/rides/{rideId}/cancel", new { reason = "unsafe" }));
            Assert.Contains(await NotificationsOf(bojan.Id), n => n.Type == "RideCancelled" && n.Message.Contains("Ride Fixer support"));
            var detail = await Json(await admin.Client.GetAsync($"/api/admin/rides/{rideId}"));
            Assert.Equal((int)RideStatus.Cancelled, detail.GetProperty("status").GetInt32());
            Assert.True(await Audited("CancelRide", rideId));
        }

        [Fact]
        public async Task An_admin_deletes_a_review()
        {
            var admin = await CreateAdminAsync();
            var driver = await RegisterAsync("Marko");
            var ana = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            await JoinRideAsync(ana, driver, rideId);
            await CompleteRideAsync(driver, rideId);
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/ratings", new { rideId, toUserId = driver.Id, score = 1, comment = "Rude" }));
            var ratingId = (await Json(await admin.Client.GetAsync("/api/admin/ratings"))).GetProperty("items")[0].GetProperty("id").GetGuid();

            await EnsureSuccess(await admin.Client.DeleteAsync($"/api/admin/ratings/{ratingId}"));

            Assert.Equal(0, (await Json(await ana.Client.GetAsync($"/api/ratings/user/{driver.Id}"))).GetArrayLength());
            Assert.True(await Audited("DeleteRating"));
        }

        [Fact]
        public async Task Reports_are_reviewed_and_the_reporter_is_thanked_once()
        {
            var admin = await CreateAdminAsync();
            var ana = await RegisterAsync("Ana");
            var marko = await RegisterAsync("Marko");
            await EnsureSuccess(await ana.Client.PostAsJsonAsync("/api/reports", new { reportedUserId = marko.Id, reason = (int)ReportReason.NoShow }));

            Assert.Equal(1, (await Json(await admin.Client.GetAsync("/api/admin/reports/open-count"))).GetProperty("count").GetInt32());
            var report = (await Json(await admin.Client.GetAsync("/api/admin/reports?status=0"))).GetProperty("items")[0];
            var reportId = report.GetProperty("id").GetGuid();
            Assert.Equal(1, report.GetProperty("reportsAboutUser").GetInt32());

            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/reports/{reportId}/close", new { status = (int)ReportStatus.Resolved, note = "warned" }));

            Assert.Contains(await NotificationsOf(ana.Id), n => n.Type == "ReportReviewed");
            Assert.True(await Audited("ResolveReport", marko.Id));
            var again = await admin.Client.PostAsJsonAsync($"/api/admin/reports/{reportId}/close", new { status = (int)ReportStatus.Dismissed });
            Assert.Equal("This report was already closed", await Message(again));
        }

        [Fact]
        public async Task A_new_admin_logs_in_with_the_temporary_password_and_cant_remove_the_main_admin()
        {
            var main = await CreateAdminAsync();

            var created = await Json(await main.Client.PostAsJsonAsync("/api/admin/admins", new { name = "Bojana", lastName = "Admin", email = "bojana@ridefixer.test" }));
            var second = await LoginAsync("bojana@ridefixer.test", created.GetProperty("temporaryPassword").GetString()!);

            var admins = await Json(await second.Client.GetAsync("/api/admin/admins"));
            Assert.Equal(2, admins.GetArrayLength());

            var removeMain = await second.Client.DeleteAsync($"/api/admin/admins/{main.Id}");
            Assert.Equal("The main admin account can't be removed.", await Message(removeMain));

            // the main admin can remove the second one, whose session ends at once
            await EnsureSuccess(await main.Client.DeleteAsync($"/api/admin/admins/{second.Id}"));
            Assert.Equal(HttpStatusCode.Unauthorized, (await second.Client.GetAsync("/api/admin/stats")).StatusCode);
            Assert.True(await Audited("RemoveAdmin", second.Id));
        }

        [Fact]
        public async Task The_audit_log_lists_the_actions_newest_first()
        {
            var admin = await CreateAdminAsync();
            var ana = await RegisterAsync();
            await EnsureSuccess(await admin.Client.PostAsJsonAsync($"/api/admin/users/{ana.Id}/suspend", new { days = 1 }));
            await EnsureSuccess(await admin.Client.PostAsync($"/api/admin/users/{ana.Id}/unsuspend", null));

            var log = (await Json(await admin.Client.GetAsync("/api/admin/audit-log"))).GetProperty("items");

            Assert.Equal("UnsuspendUser", log[0].GetProperty("action").GetString());
            Assert.Equal("SuspendUser", log[1].GetProperty("action").GetString());
            Assert.Equal("Ride Fixer Admin", log[0].GetProperty("adminName").GetString());
        }
    }
}
