using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.IntegrationTests.Infrastructure;
using RideVasil.Services.Helpers;

namespace RideVasil.IntegrationTests.Tests
{
    // Ride search against real SQL. The unit tests only proved the filters are PASSED to the
    // repository; these prove the query in RideRepository.SearchAsync actually filters correctly.
    public class SearchTests : IntegrationTest
    {
        public SearchTests(ApiFactory factory) : base(factory) { }

        private async Task<List<Guid>> Search(TestUser searcher, string query = "")
        {
            var url = $"/api/rides/search?fromCityId={await CityId("Skopje")}&toCityId={await CityId("Ohrid")}{query}";
            var response = await searcher.Client.GetAsync(url);
            await EnsureSuccess(response);
            return (await Json(response)).EnumerateArray().Select(r => r.GetProperty("id").GetGuid()).ToList();
        }

        [Fact]
        public async Task Only_published_upcoming_rides_on_the_route_are_found()
        {
            var driver = await RegisterAsync("Marko");
            var searcher = await RegisterAsync("Ana");
            var active = await CreateActiveRideAsync(driver);
            var otherRoute = await CreateActiveRideAsync(driver, from: "Skopje", to: "Bitola");
            var cancelled = await CreateActiveRideAsync(driver);
            await EnsureSuccess(await driver.Client.PostAsync($"/api/rides/{cancelled}/cancel", null));
            var departed = await CreateActiveRideAsync(driver);
            await using (var db = Factory.NewDbContext())
                await db.Rides.Where(r => r.Id == departed).ExecuteUpdateAsync(s => s.SetProperty(r => r.DepartureTime, DateTime.UtcNow.AddHours(-1)));

            var found = await Search(searcher);

            Assert.Equal(new[] { active }, found);
            Assert.DoesNotContain(otherRoute, found);
        }

        [Fact]
        public async Task Seats_price_and_driver_gender_filters_work_in_the_database()
        {
            var marko = await RegisterAsync("Marko", gender: Gender.Male);
            var elena = await RegisterAsync("Elena", gender: Gender.Female);
            var searcher = await RegisterAsync("Ana");
            var cheapSmall = await CreateActiveRideAsync(marko, seats: 1, price: 300);
            var expensiveBig = await CreateActiveRideAsync(marko, seats: 4, price: 900);
            var byElena = await CreateActiveRideAsync(elena, seats: 3, price: 500);

            Assert.Equal(new HashSet<Guid> { expensiveBig, byElena }, (await Search(searcher, "&minSeats=2")).ToHashSet());
            Assert.Equal(new HashSet<Guid> { cheapSmall, byElena }, (await Search(searcher, "&maxPrice=500")).ToHashSet());
            Assert.Equal(new[] { byElena }, await Search(searcher, "&driverGender=1"));
        }

        [Fact]
        public async Task Sorting_by_price_and_paging_work()
        {
            var driver = await RegisterAsync("Marko");
            var searcher = await RegisterAsync("Ana");
            var mid = await CreateActiveRideAsync(driver, price: 500);
            var cheap = await CreateActiveRideAsync(driver, price: 300);
            var dear = await CreateActiveRideAsync(driver, price: 900);

            Assert.Equal(new[] { cheap, mid, dear }, await Search(searcher, "&sortBy=price&sortOrder=asc"));
            Assert.Equal(new[] { dear, mid, cheap }, await Search(searcher, "&sortBy=price&sortOrder=desc"));
            Assert.Equal(new[] { dear }, await Search(searcher, "&sortBy=price&sortOrder=asc&page=2&pageSize=2"));
        }

        [Fact]
        public async Task The_driver_rating_filter_uses_the_ratings_in_the_database()
        {
            var good = await RegisterAsync("Marko");
            var poor = await RegisterAsync("Bojan");
            var unrated = await RegisterAsync("Elena");
            var searcher = await RegisterAsync("Ana");
            var goodRide = await CreateActiveRideAsync(good);
            var poorRide = await CreateActiveRideAsync(poor);
            await CreateActiveRideAsync(unrated);
            await using (var db = Factory.NewDbContext())
            {
                db.Ratings.AddRange(
                    new Rating { Id = Guid.NewGuid(), RideId = goodRide, FromUserId = searcher.Id, ToUserId = good.Id, Score = 5 },
                    new Rating { Id = Guid.NewGuid(), RideId = goodRide, FromUserId = poor.Id, ToUserId = good.Id, Score = 4 },
                    new Rating { Id = Guid.NewGuid(), RideId = poorRide, FromUserId = searcher.Id, ToUserId = poor.Id, Score = 2 });
                await db.SaveChangesAsync();
            }

            // average 4.5 passes, 2.0 doesn't, and drivers without ratings are left out by this filter
            Assert.Equal(new[] { goodRide }, await Search(searcher, "&minDriverRating=4"));
        }

        [Fact]
        public async Task Rides_of_suspended_drivers_are_hidden()
        {
            var driver = await RegisterAsync("Marko");
            var searcher = await RegisterAsync("Ana");
            await CreateActiveRideAsync(driver);
            await using (var db = Factory.NewDbContext())
                await db.Users.Where(u => u.Id == driver.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsSuspended, true));

            Assert.Empty(await Search(searcher));
        }

        [Fact]
        public async Task A_block_hides_rides_in_both_directions()
        {
            var driver = await RegisterAsync("Marko");
            var blocker = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver);
            Assert.Equal(new[] { rideId }, await Search(blocker));

            await EnsureSuccess(await blocker.Client.PostAsync($"/api/blocks/{driver.Id}", null));
            Assert.Empty(await Search(blocker));

            // the other direction: a ride whose ACCEPTED passenger was blocked by the searcher
            var otherDriver = await RegisterAsync("Elena");
            var blockedPassengerRide = await CreateActiveRideAsync(otherDriver);
            var bojan = await RegisterAsync("Bojan");
            await JoinRideAsync(bojan, otherDriver, blockedPassengerRide);
            Assert.Equal(new[] { blockedPassengerRide }, await Search(blocker));

            await EnsureSuccess(await blocker.Client.PostAsync($"/api/blocks/{bojan.Id}", null));
            Assert.Empty(await Search(blocker));
        }

        [Fact]
        public async Task Searching_a_day_finds_rides_on_that_day_in_North_Macedonian_time()
        {
            // 23:30 UTC is already the NEXT day in Skopje (00:30 in winter, 01:30 in summer)
            var departureUtc = DateTime.UtcNow.Date.AddDays(5).AddHours(23).AddMinutes(30);
            var localDay = DateOnly.FromDateTime(LocalTime.FromUtc(departureUtc));
            var driver = await RegisterAsync("Marko");
            var searcher = await RegisterAsync("Ana");
            var rideId = await CreateActiveRideAsync(driver, departureUtc: departureUtc);

            // the user picks the day they see on the ride: the local one
            var found = await Search(searcher, $"&departureDate={localDay:yyyy-MM-dd}");

            Assert.Equal(new[] { rideId }, found);
        }
    }
}
