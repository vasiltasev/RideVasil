using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Rides;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using RideVasil.Services.Interfaces;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for the READ side of RideService: search, ride details, my rides, past rides
    // and the people you can rate. (RideServiceTests covers the actions: create, edit, cancel...)
    public class RideServiceReadTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly IRatingRepository _ratingRepository = Substitute.For<IRatingRepository>();
        private readonly IRatingService _ratingService = Substitute.For<IRatingService>();
        private readonly IWaitlistRepository _waitlistRepository = Substitute.For<IWaitlistRepository>();
        private readonly RideService _service;

        private readonly Guid _me = Guid.NewGuid();
        private readonly User _ana = new() { Id = Guid.NewGuid(), Name = "Ana", LastName = "Petrova", ProfilePictureUrl = "/uploads/ana.jpg" };
        private readonly User _bojan = new() { Id = Guid.NewGuid(), Name = "Bojan", LastName = "Ristov" };

        public RideServiceReadTests()
        {
            _service = new RideService(_rides, _ratingRepository, _requests, _users, _ratingService,
                Substitute.For<IExternalPassengerRepository>(), Substitute.For<INotificationService>(),
                Substitute.For<IRideAlertService>(), Substitute.For<IWaitlistService>(), _waitlistRepository,
                Substitute.For<ICityRepository>(), _clock);

            _users.GetByIdAsync(_ana.Id).Returns(_ana);
            _users.GetByIdAsync(_bojan.Id).Returns(_bojan);
            _waitlistRepository.GetPositionsAsync(default, default!).ReturnsForAnyArgs(new Dictionary<Guid, int>());
            _waitlistRepository.GetCountsAsync(default!).ReturnsForAnyArgs(new Dictionary<Guid, int>());
        }

        // a ride whose requests carry the passenger (what the database loads), stored in the repository
        private Ride Stored(Builders.RideBuilder builder, params (User Passenger, RideRequestStatus Status)[] requests)
        {
            var ride = builder.Build();
            foreach (var (passenger, status) in requests)
                ride.RideRequests.Add(new RideRequest { Id = Guid.NewGuid(), RideId = ride.Id, PassengerId = passenger.Id, Passenger = passenger, Status = status });

            var driver = new User { Id = ride.DriverId, Name = ride.Driver.Name, LastName = ride.Driver.LastName, ProfilePictureUrl = "/uploads/driver.jpg" };
            ride.Driver = driver;
            _users.GetByIdAsync(ride.DriverId).Returns(driver);
            _rides.GetByIdAsync(ride.Id).Returns(ride);
            _requests.GetByRideIdAsync(ride.Id).Returns(ride.RideRequests.ToList());
            _requests.GetAcceptedPassengerIds(ride.Id).Returns(ride.RideRequests
                .Where(r => r.Status == RideRequestStatus.Accepted).Select(r => r.PassengerId).ToList());
            return ride;
        }

        // ================================================================== search

        private static RideSearchRequest Search() => new() { FromCityId = 1, ToCityId = 2 };

        private void SearchReturns(params Ride[] rides) =>
            _rides.SearchAsync(default, default, default, default, default, default, default, default, default, default, default, default, default, default)
                .ReturnsForAnyArgs(rides.ToList());

        [Fact]
        public async Task Search_returns_rides_with_rating_passengers_and_my_status()
        {
            var ride = Stored(ARide().Active(), (_ana, RideRequestStatus.Accepted), (_bojan, RideRequestStatus.Pending));
            SearchReturns(ride);
            _ratingService.GetAverageForUserAsync(ride.DriverId).Returns(4.5);
            _requests.GetByRideAndPassengerAsync(ride.Id, _me).Returns(new RideRequest { Status = RideRequestStatus.Pending });

            var result = Assert.Single(await _service.SearchAsync(Search(), _me));

            Assert.Equal("Skopje", result.FromCityName);
            Assert.Equal(4.5, result.DriverRating);
            Assert.Equal(RideRequestStatus.Pending, result.MyRequestStatus);
            Assert.Equal("/uploads/driver.jpg", result.DriverProfilePictureUrl);
            Assert.Equal("Ana", Assert.Single(result.Passengers).Name);    // only accepted passengers are shown
            Assert.Null(result.WaitlistPosition);
        }

        [Fact]
        public async Task Search_shows_my_place_on_a_waiting_list()
        {
            var ride = Stored(ARide().Active().WithSeats(0));
            SearchReturns(ride);
            _waitlistRepository.GetPositionsAsync(_me, Arg.Any<IEnumerable<Guid>>()).Returns(new Dictionary<Guid, int> { [ride.Id] = 2 });

            var result = Assert.Single(await _service.SearchAsync(Search(), _me));

            Assert.Equal(2, result.WaitlistPosition);
        }

        [Fact]
        public async Task Search_only_asks_for_active_rides_and_passes_the_filters()
        {
            SearchReturns();
            var request = new RideSearchRequest
            {
                FromCityId = 1, ToCityId = 2, DepartureDate = new DateTime(2026, 11, 14),
                DriverGender = 1, SortBy = "price", SortOrder = "asc", MinSeats = 2, MaxPrice = 500, MinDriverRating = 4,
                Page = 2, PageSize = 20
            };

            await _service.SearchAsync(request, _me);

            // 14 Nov in Skopje (UTC+1 in winter) = from 13 Nov 23:00 UTC to 14 Nov 23:00 UTC
            await _rides.Received(1).SearchAsync(1, 2,
                new DateTime(2026, 11, 13, 23, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 11, 14, 23, 0, 0, DateTimeKind.Utc),
                RideStatus.Active, 1, "price", "asc", 2, 500m, 4.0, 2, 20, _me);
        }

        [Theory]
        [InlineData(0, 0, 1, 10)]      // no paging: page 1, 10 per page
        [InlineData(-3, 51, 1, 10)]    // more than 50 per page falls back to 10
        [InlineData(3, 50, 3, 50)]
        public async Task Search_pages_sensibly(int page, int pageSize, int expectedPage, int expectedSize)
        {
            SearchReturns();
            var request = Search();
            request.Page = page;
            request.PageSize = pageSize;

            await _service.SearchAsync(request, _me);

            await _rides.Received(1).SearchAsync(1, 2, null, null, RideStatus.Active, null, null, null, null, null, null, expectedPage, expectedSize, _me);
        }

        [Theory]
        [InlineData(0, 2, null, null, null, null, "Please choose both cities from the list")]
        [InlineData(1, 2, 7, null, null, null, "Unknown driver gender")]
        [InlineData(1, 2, null, 0, null, null, "Minimum seats must be at least 1")]
        [InlineData(1, 2, null, null, 0.0, null, "Maximum price must be greater than 0")]
        [InlineData(1, 2, null, null, null, 5.5, "Driver rating must be between 1 and 5")]
        [InlineData(1, 2, null, null, null, 0.5, "Driver rating must be between 1 and 5")]
        public async Task Bad_search_filters_are_refused(int from, int to, int? gender, int? minSeats, double? maxPrice, double? minRating, string expected)
        {
            var request = new RideSearchRequest
            {
                FromCityId = from, ToCityId = to, DriverGender = gender, MinSeats = minSeats,
                MaxPrice = (decimal?)maxPrice, MinDriverRating = minRating
            };

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.SearchAsync(request, _me));
            Assert.Equal(expected, ex.Message);
        }

        // ================================================================== ride details

        [Fact]
        public async Task Ride_details_include_the_driver_rating_and_my_request()
        {
            var ride = Stored(ARide().Active().WithOfflinePassenger("Dimitar", "Iliev"));
            _ratingService.GetAverageForUserAsync(ride.DriverId).Returns(3.8);
            _requests.GetByRideAndPassengerAsync(ride.Id, _me).Returns(new RideRequest { Status = RideRequestStatus.Accepted });

            var details = await _service.GetByIdAsync(ride.Id, _me);

            Assert.Equal(3.8, details.DriverRating);
            Assert.Equal(RideRequestStatus.Accepted, details.MyRequestStatus);
            Assert.Equal("SK 1234 AB", details.LicensePlate);
            Assert.Equal("Dimitar", Assert.Single(details.ExternalPassengers).Name);
        }

        [Fact]
        public async Task Ride_details_without_a_request_have_no_status()
        {
            var ride = Stored(ARide().Active());

            Assert.Null((await _service.GetByIdAsync(ride.Id, _me)).MyRequestStatus);
        }

        [Fact]
        public async Task Details_of_an_unknown_ride_say_not_found()
        {
            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(Guid.NewGuid(), _me));
            Assert.Equal("Ride not found", ex.Message);
        }

        // ================================================================== my rides

        [Fact]
        public async Task My_rides_as_a_driver_show_accepted_passengers_and_the_waiting_count()
        {
            var ride = Stored(ARide().DrivenBy(_me).Active().WithSeats(0), (_ana, RideRequestStatus.Accepted), (_bojan, RideRequestStatus.Rejected));
            _rides.GetByDriverIdAsync(_me).Returns(new List<Ride> { ride });
            _waitlistRepository.GetCountsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new Dictionary<Guid, int> { [ride.Id] = 4 });

            var item = Assert.Single(await _service.GetByDriverAsync(_me));

            Assert.Equal("Ana", Assert.Single(item.Passengers).Name);
            Assert.Equal(4, item.WaitlistCount);
        }

        [Fact]
        public async Task A_ride_nobody_waits_for_has_a_waiting_count_of_0()
        {
            var ride = Stored(ARide().DrivenBy(_me).Active());
            _rides.GetByDriverIdAsync(_me).Returns(new List<Ride> { ride });

            Assert.Equal(0, Assert.Single(await _service.GetByDriverAsync(_me)).WaitlistCount);
        }

        [Fact]
        public async Task Upcoming_rides_as_a_passenger_include_the_request_ids_of_passengers()
        {
            var ride = Stored(ARide().Active(), (_ana, RideRequestStatus.Accepted), (_bojan, RideRequestStatus.Pending));
            _rides.GetUpcomingForPassengerAsync(_ana.Id).Returns(new List<Ride> { ride });
            _ratingService.GetAverageForUserAsync(ride.DriverId).Returns(5);

            var item = Assert.Single(await _service.GetUpcomingPassengerRidesAsync(_ana.Id));

            var passenger = Assert.Single(item.Passengers);
            Assert.Equal(ride.RideRequests.First().Id, passenger.RideRequestId);
            Assert.Equal(5, item.DriverRating);
        }

        [Fact]
        public async Task Completed_rides_show_my_own_request_status_and_each_drivers_rating_once()
        {
            var first = Stored(ARide().Completed(), (_ana, RideRequestStatus.Accepted));
            var second = Stored(ARide().DrivenBy(first.DriverId).Completed(), (_ana, RideRequestStatus.Accepted));
            _rides.GetCompletedRidesForUserAsync(_ana.Id).Returns(new List<Ride> { first, second });
            _ratingService.GetAverageForUserAsync(first.DriverId).Returns(4.2);

            var rides = await _service.GetCompletedRidesForUserAsync(_ana.Id);

            Assert.Equal(2, rides.Count);
            Assert.All(rides, r => Assert.Equal(RideRequestStatus.Accepted, r.MyRequestStatus));
            Assert.All(rides, r => Assert.Equal(4.2, r.DriverRating));
            await _ratingService.Received(1).GetAverageForUserAsync(first.DriverId);   // same driver, one lookup
        }

        // ================================================================== past rides

        [Fact]
        public async Task Past_rides_include_completed_rides_I_drove_and_rode_in()
        {
            var drove = Stored(ARide().DrivenBy(_me).Completed());
            var droveCancelled = Stored(ARide().DrivenBy(_me).Cancelled());
            var rode = Stored(ARide().Completed());
            var rodeUpcoming = Stored(ARide().Active());
            var declined = Stored(ARide().Completed());
            _rides.GetByDriverIdAsync(_me).Returns(new List<Ride> { drove, droveCancelled });
            _requests.GetByPassengerIdAsync(_me).Returns(new List<RideRequest>
            {
                new() { RideId = rode.Id, Status = RideRequestStatus.Accepted },
                new() { RideId = rodeUpcoming.Id, Status = RideRequestStatus.Accepted },
                new() { RideId = declined.Id, Status = RideRequestStatus.Rejected },
                new() { RideId = Guid.NewGuid(), Status = RideRequestStatus.Accepted }   // a ride that no longer exists
            });

            var past = await _service.GetPastRidesAsync(_me);

            Assert.Equal(2, past.Count);
            Assert.True(past.Single(p => p.RideId == drove.Id).IsDriver);
            Assert.False(past.Single(p => p.RideId == rode.Id).IsDriver);
            Assert.Equal("Marko", past[1].DriverName);
        }

        // ================================================================== people to rate

        [Fact]
        public async Task People_to_rate_leaves_out_those_I_already_rated()
        {
            var ride = Stored(ARide().DrivenBy(_me).Completed(), (_ana, RideRequestStatus.Accepted), (_bojan, RideRequestStatus.Accepted));
            _ratingRepository.ExistsAsync(ride.Id, _me, _bojan.Id).Returns(true);

            var result = await _service.GetRideParticipantsToRateAsync(ride.Id, _me);

            Assert.True(result.IsDriver);
            Assert.Equal("Ana", Assert.Single(result.Passengers).Name);
            Assert.Null(result.Driver);     // the driver is never offered themselves
        }

        [Fact]
        public async Task A_passenger_is_never_offered_themselves()
        {
            var ride = Stored(ARide().Completed(), (_ana, RideRequestStatus.Accepted), (_bojan, RideRequestStatus.Accepted));

            var result = await _service.GetRideParticipantsToRateAsync(ride.Id, _ana.Id);

            Assert.Equal("Bojan", Assert.Single(result.Passengers).Name);
            Assert.Equal(ride.DriverId, result.Driver!.Id);
        }

        // only the driver and accepted passengers may see who was on a ride
        [Theory]
        [InlineData(RideRequestStatus.Pending)]
        [InlineData(RideRequestStatus.Rejected)]
        public async Task People_not_on_the_ride_cant_see_its_participants(RideRequestStatus status)
        {
            var ride = Stored(ARide().Completed(), (_ana, RideRequestStatus.Accepted), (_bojan, status));
            var stranger = Guid.NewGuid();

            foreach (var userId in new[] { _bojan.Id, stranger })
            {
                var toRate = await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetRideParticipantsToRateAsync(ride.Id, userId));
                var all = await Assert.ThrowsAsync<ForbiddenException>(() => _service.GetRideParticipantsAsync(ride.Id, userId));

                Assert.Equal("You are not part of this ride", toRate.Message);
                Assert.Equal("You are not part of this ride", all.Message);
            }
        }

        [Fact]
        public async Task A_passenger_who_rated_the_driver_gets_no_driver_to_rate()
        {
            var ride = Stored(ARide().Completed(), (_ana, RideRequestStatus.Accepted));
            _ratingRepository.ExistsAsync(ride.Id, _ana.Id, ride.DriverId).Returns(true);

            var result = await _service.GetRideParticipantsToRateAsync(ride.Id, _ana.Id);

            Assert.False(result.IsDriver);
            Assert.Null(result.Driver);
        }

        [Fact]
        public async Task A_passenger_who_hasnt_rated_yet_gets_the_driver()
        {
            var ride = Stored(ARide().Completed(), (_ana, RideRequestStatus.Accepted));

            var result = await _service.GetRideParticipantsToRateAsync(ride.Id, _ana.Id);

            Assert.Equal(ride.DriverId, result.Driver!.Id);
        }

        [Fact]
        public async Task The_participants_list_has_driver_passengers_and_offline_passengers()
        {
            var ride = Stored(ARide().Completed().WithOfflinePassenger("Dimitar", "Iliev"),
                (_ana, RideRequestStatus.Accepted), (_bojan, RideRequestStatus.Rejected));

            var result = await _service.GetRideParticipantsAsync(ride.Id, _ana.Id);

            Assert.Equal(ride.DriverId, result.Driver!.Id);
            Assert.Equal("Ana", Assert.Single(result.Passengers).Name);
            Assert.Equal("Dimitar", Assert.Single(result.ExternalPassengers).Name);
        }

        [Fact]
        public async Task Participants_are_only_listed_for_completed_rides()
        {
            var ride = Stored(ARide().DrivenBy(_me).Active());

            Assert.Equal("Ride not completed",
                (await Assert.ThrowsAsync<BadRequestException>(() => _service.GetRideParticipantsToRateAsync(ride.Id, _me))).Message);
            Assert.Equal("Ride is not completed",
                (await Assert.ThrowsAsync<BadRequestException>(() => _service.GetRideParticipantsAsync(ride.Id, _me))).Message);
        }

        [Fact]
        public async Task Participants_of_an_unknown_ride_say_not_found()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetRideParticipantsToRateAsync(Guid.NewGuid(), _me));
            await Assert.ThrowsAsync<NotFoundException>(() => _service.GetRideParticipantsAsync(Guid.NewGuid(), _me));
        }
    }
}
