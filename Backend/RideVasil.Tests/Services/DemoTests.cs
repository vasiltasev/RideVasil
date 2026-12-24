using Microsoft.Extensions.Configuration;
using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Demo;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;

namespace RideVasil.Tests.Services
{
    // The made-up data itself: whatever day it is built, it must look like data real users could have made.
    public class DemoDataBuilderTests
    {
        private static readonly List<City> Cities = new[] { "Skopje", "Ohrid", "Bitola", "Strumica" }
            .Select((name, i) => new City { Id = i + 1, Name = name }).ToList();

        // 04:00 in Skopje: the whole day is still ahead
        private static readonly DateTime EarlyMorning = new(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);

        private static DemoData Build(DateTime now) => DemoDataBuilder.Build(now, Cities, "hash");

        private static DateOnly LocalDay(DateTime utc) => DateOnly.FromDateTime(LocalTime.FromUtc(utc));

        [Fact]
        public void Every_route_has_rides_on_each_of_the_next_seven_days()
        {
            var data = Build(EarlyMorning);

            for (var day = 0; day <= 7; day++)
            {
                foreach (var route in DemoRoutes.All)
                {
                    var rides = data.Rides.Count(r => r.Status == RideStatus.Active &&
                        DemoPeople.HostIds.Contains(r.DriverId) &&
                        LocalDay(r.DepartureTime) == LocalDay(EarlyMorning).AddDays(day) &&
                        r.FromCityId == Cities.Single(c => c.Name == route.From).Id &&
                        r.ToCityId == Cities.Single(c => c.Name == route.To).Id);

                    Assert.Equal(2, rides);
                }
            }
        }

        [Fact]
        public void Built_in_the_evening_no_upcoming_ride_is_in_the_past()
        {
            var evening = new DateTime(2026, 7, 1, 19, 0, 0, DateTimeKind.Utc);

            Assert.All(Build(evening).Rides.Where(r => r.Status == RideStatus.Active), r => Assert.True(r.DepartureTime > evening));
        }

        [Fact]
        public void Nobody_is_in_two_cars_at_the_same_time()
        {
            var data = Build(EarlyMorning);
            var hostRides = data.Rides.Where(r => r.Status == RideStatus.Active && DemoPeople.HostIds.Contains(r.DriverId));

            // morning rides and afternoon rides are the two slots of a day
            foreach (var slot in hostRides.GroupBy(r => (LocalDay(r.DepartureTime), LocalTime.FromUtc(r.DepartureTime).Hour < 12)))
            {
                var rideIds = slot.Select(r => r.Id).ToHashSet();
                var people = slot.Select(r => r.DriverId)
                    .Concat(data.Requests.Where(q => rideIds.Contains(q.RideId)).Select(q => q.PassengerId))
                    .ToList();

                Assert.Equal(people.Count, people.Distinct().Count());
            }
        }

        [Fact]
        public void Free_seats_match_the_accepted_passengers_and_some_rides_are_full()
        {
            var data = Build(EarlyMorning);

            Assert.All(data.Rides, r => Assert.Equal(
                3 - data.Requests.Count(q => q.RideId == r.Id && q.Status == RideRequestStatus.Accepted), r.AvailableSeats));
            Assert.Contains(data.Rides, r => r.AvailableSeats == 0);
        }

        [Fact]
        public void Ratings_are_only_between_people_who_shared_a_finished_ride()
        {
            var data = Build(EarlyMorning);

            Assert.All(data.Ratings, rating =>
            {
                var ride = data.Rides.Single(r => r.Id == rating.RideId);
                var members = data.Requests.Where(q => q.RideId == ride.Id && q.Status == RideRequestStatus.Accepted)
                    .Select(q => q.PassengerId).Append(ride.DriverId).ToList();

                Assert.Equal(RideStatus.Completed, ride.Status);
                Assert.Contains(rating.FromUserId, members);
                Assert.Contains(rating.ToUserId, members);
                Assert.NotEqual(rating.FromUserId, rating.ToUserId);
                Assert.True(rating.CreatedAt < EarlyMorning);
            });
            // every driver in the search results has a rating
            Assert.All(DemoPeople.HostIds, id => Assert.Contains(data.Ratings, r => r.ToUserId == id));
        }

        [Fact]
        public void The_people_and_cars_follow_the_same_rules_as_real_input()
        {
            var data = Build(EarlyMorning);

            Assert.All(data.Users, u =>
            {
                Assert.Equal(u.Name, InputRules.Name(u.Name, "Name"));
                Assert.Equal(u.LastName, InputRules.Name(u.LastName, "Last name"));
                Assert.Equal(u.Email, InputRules.Email(u.Email));
                Assert.Equal(u.Phone, InputRules.Phone(u.Phone));
                Assert.True(u.EmailConfirmed);
            });
            Assert.All(data.Rides, r =>
            {
                Assert.Equal(r.LicensePlate, InputRules.LicensePlate(r.LicensePlate));
                Assert.Equal(r.CarMake, InputRules.CarText(r.CarMake, "Make"));
                Assert.Equal(r.CarModel, InputRules.CarText(r.CarModel, "Model"));
                Assert.Equal(r.PricePerSeat, InputRules.Price(r.PricePerSeat));
            });
        }
    }

    public class DemoServiceTests
    {
        private readonly IDemoRepository _demo = Substitute.For<IDemoRepository>();
        private readonly ICityRepository _cities = Substitute.For<ICityRepository>();
        private readonly IUserService _users = Substitute.For<IUserService>();
        private readonly IRideRequestService _requests = Substitute.For<IRideRequestService>();
        private readonly IConfiguration _configuration = Substitute.For<IConfiguration>();
        private readonly TimeProvider _clock = Substitute.For<TimeProvider>();

        private readonly DemoService _service;

        public DemoServiceTests()
        {
            _configuration["Demo:Enabled"].Returns("true");
            _cities.GetAllAsync().Returns(new[] { "Skopje", "Ohrid", "Bitola", "Strumica" }
                .Select((name, i) => new City { Id = i + 1, Name = name }).ToList());
            _demo.ReplaceAsync(default!, default!, default).ReturnsForAnyArgs(true);
            _service = new DemoService(_demo, _cities, _users, _requests, _configuration, _clock);
        }

        private void NowIs(int day, int hourUtc) =>
            _clock.GetUtcNow().Returns(new DateTimeOffset(2026, 12, day, hourUtc, 0, 0, TimeSpan.Zero));

        private void LastRefreshWas(int day, int hourUtc) =>
            _demo.GetLastRefreshAsync(default!).ReturnsForAnyArgs(new DateTime(2026, 12, day, hourUtc, 0, 0, DateTimeKind.Utc));

        // 04:00 in Skopje is 03:00 UTC in winter
        [Theory]
        [InlineData(24, 12, 24, 8, false)]   // already refreshed this morning
        [InlineData(24, 12, 23, 20, true)]   // last refreshed yesterday
        [InlineData(24, 2, 23, 20, false)]   // 03:00 at night still belongs to the day before
        [InlineData(24, 3, 23, 20, true)]    // 04:00: a new day
        public async Task Refreshes_once_a_day_after_four_in_the_morning(int day, int hour, int lastDay, int lastHour, bool expected)
        {
            NowIs(day, hour);
            LastRefreshWas(lastDay, lastHour);

            Assert.Equal(expected, await _service.RefreshIfNeededAsync());
            await _demo.ReceivedWithAnyArgs(expected ? 1 : 0).ReplaceAsync(default!, default!, default);
        }

        [Fact]
        public async Task Builds_the_data_the_first_time()
        {
            NowIs(24, 12);
            _demo.GetLastRefreshAsync(default!).ReturnsForAnyArgs((DateTime?)null);

            Assert.True(await _service.RefreshIfNeededAsync());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("false")]
        public async Task Switched_off_it_does_nothing(string? setting)
        {
            _configuration["Demo:Enabled"].Returns(setting);

            var info = await _service.GetInfoAsync();

            Assert.False(info.Enabled);
            Assert.Empty(info.Accounts);
            Assert.Empty(info.Routes);
            Assert.False(await _service.RefreshIfNeededAsync());
            Assert.Equal(0, await _service.AcceptWaitingRequestsAsync(TimeSpan.Zero));
            await Assert.ThrowsAsync<NotFoundException>(() => _service.LoginAsync("ana"));
            await _users.DidNotReceiveWithAnyArgs().LoginToDemoAsync(default);
            await _demo.DidNotReceiveWithAnyArgs().ReplaceAsync(default!, default!, default);
        }

        [Fact]
        public async Task Logs_in_as_the_chosen_account_and_refuses_any_other_name()
        {
            var tokens = new LoginResponse { Token = "jwt" };
            _users.LoginToDemoAsync(DemoPeople.Marko.Id).Returns(tokens);

            Assert.Same(tokens, await _service.LoginAsync("marko"));
            await Assert.ThrowsAsync<BadRequestException>(() => _service.LoginAsync("stefan"));
        }

        [Fact]
        public async Task One_request_that_cannot_be_accepted_does_not_stop_the_others()
        {
            NowIs(24, 12);
            var (cancelled, waiting, driver) = (Guid.NewGuid(), Guid.NewGuid(), DemoPeople.HostIds[0]);
            _demo.GetWaitingRequestsAsync(default!, default).ReturnsForAnyArgs(
                new List<WaitingRequest> { new(cancelled, driver), new(waiting, driver) });
            _requests.AcceptAsync(cancelled, driver).Returns(Task.FromException(new BadRequestException("Ride request already processed")));

            Assert.Equal(1, await _service.AcceptWaitingRequestsAsync(TimeSpan.FromSeconds(10)));
            await _requests.Received(1).AcceptAsync(waiting, driver);
        }
    }
}
