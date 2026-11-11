using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Ratings;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;
using static RideVasil.Tests.Builders.RideBuilder;

namespace RideVasil.Tests.Services
{
    // Unit tests for RatingService: who may rate whom after a ride, and the averages.
    public class RatingServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly IRatingRepository _ratings = Substitute.For<IRatingRepository>();
        private readonly IRideRepository _rides = Substitute.For<IRideRepository>();
        private readonly IRideRequestRepository _requests = Substitute.For<IRideRequestRepository>();
        private readonly IUserRepository _users = Substitute.For<IUserRepository>();
        private readonly RatingService _service;

        private readonly Guid _ana = Guid.NewGuid();      // a passenger on the ride
        private readonly Guid _bojan = Guid.NewGuid();    // another passenger
        private readonly Ride _ride;

        public RatingServiceTests()
        {
            _service = new RatingService(_ratings, _rides, _requests, _users, _clock);

            // a finished ride with Ana and Bojan as accepted passengers
            _ride = ARide().Completed().WithAcceptedPassenger(_ana).WithAcceptedPassenger(_bojan).Build();
            _rides.GetByIdAsync(_ride.Id).Returns(_ride);
            _requests.ExistsAcceptedRequestAsync(_ride.Id, _ana).Returns(true);
            _requests.ExistsAcceptedRequestAsync(_ride.Id, _bojan).Returns(true);
        }

        private CreateRatingRequest Rate(Guid toUserId, int score = 5, string? comment = null) =>
            new() { RideId = _ride.Id, ToUserId = toUserId, Score = score, Comment = comment };

        // ------------------------------------------------------------------ creating a rating

        [Fact]
        public async Task A_passenger_can_rate_the_driver()
        {
            await _service.CreateAsync(Rate(_ride.DriverId, 5, "  Great driver  "), _ana);

            await _ratings.Received(1).AddAsync(Arg.Is<Rating>(r =>
                r.FromUserId == _ana && r.ToUserId == _ride.DriverId && r.Score == 5 &&
                r.Comment == "Great driver" && r.CreatedAt == _clock.GetUtcNow().UtcDateTime));
        }

        [Fact]
        public async Task The_driver_can_rate_a_passenger()
        {
            await _service.CreateAsync(Rate(_ana, 4), _ride.DriverId);

            await _ratings.Received(1).AddAsync(Arg.Is<Rating>(r => r.FromUserId == _ride.DriverId && r.ToUserId == _ana));
        }

        [Fact]
        public async Task Passengers_can_rate_each_other()
        {
            await _service.CreateAsync(Rate(_bojan, 3), _ana);

            await _ratings.Received(1).AddAsync(Arg.Any<Rating>());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        public async Task The_score_must_be_1_to_5(int score)
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(_ride.DriverId, score), _ana));
            Assert.Equal("Score must be between 1 and 5", ex.Message);
        }

        [Fact]
        public async Task The_comment_can_be_at_most_500_characters()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(_ride.DriverId, 5, new string('x', 501)), _ana));
            Assert.Equal("Comment can be at most 500 characters", ex.Message);
        }

        [Fact]
        public async Task An_unknown_ride_says_not_found()
        {
            var request = Rate(_ride.DriverId);
            request.RideId = Guid.NewGuid();

            var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(request, _ana));
            Assert.Equal("Ride not found", ex.Message);
        }

        [Fact]
        public async Task Only_completed_rides_can_be_rated()
        {
            _ride.Status = Domain.Enums.RideStatus.Active;

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(_ride.DriverId), _ana));
            Assert.Equal("Ratings allowed only for completed rides", ex.Message);
        }

        [Fact]
        public async Task Someone_who_wasnt_on_the_ride_cant_rate()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(_ride.DriverId), Guid.NewGuid()));
            Assert.Equal("You did not participate in this ride", ex.Message);
        }

        [Fact]
        public async Task You_can_only_rate_people_who_were_on_the_ride()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(Guid.NewGuid()), _ana));
            Assert.Equal("Rated user did not participate in this ride", ex.Message);
        }

        [Fact]
        public async Task You_cant_rate_yourself()
        {
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(_ana), _ana));
            Assert.Equal("You cannot rate yourself", ex.Message);
        }

        [Fact]
        public async Task You_can_rate_each_person_only_once_per_ride()
        {
            _ratings.ExistsAsync(_ride.Id, _ana, _ride.DriverId).Returns(true);

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(Rate(_ride.DriverId), _ana));

            Assert.Equal("You already rated this user", ex.Message);
            await _ratings.DidNotReceive().AddAsync(Arg.Any<Rating>());
        }

        // ------------------------------------------------------------------ reading ratings

        private static Rating RatingFrom(Guid fromUserId, Guid toUserId, int score) =>
            new() { Id = Guid.NewGuid(), FromUserId = fromUserId, ToUserId = toUserId, Score = score };

        [Fact]
        public async Task The_average_of_no_ratings_is_0()
        {
            _ratings.GetForUserAsync(_ana).Returns(new List<Rating>());

            Assert.Equal(0, await _service.GetAverageForUserAsync(_ana));
        }

        [Fact]
        public async Task The_average_is_computed_from_the_ratings()
        {
            _ratings.GetForUserAsync(_ana).Returns(new List<Rating> { RatingFrom(_bojan, _ana, 5), RatingFrom(_ride.DriverId, _ana, 4) });

            Assert.Equal(4.5, await _service.GetAverageForUserAsync(_ana));
        }

        [Fact]
        public async Task Reviews_show_the_reviewers_name_looked_up_once_each()
        {
            var bojan = new User { Id = _bojan, Name = "Bojan", LastName = "Ristov" };
            _users.GetByIdAsync(_bojan).Returns(bojan);
            var unknownReviewer = Guid.NewGuid();     // e.g. a removed account
            _ratings.GetForUserAsync(_ana).Returns(new List<Rating>
            {
                RatingFrom(_bojan, _ana, 5), RatingFrom(_bojan, _ana, 4), RatingFrom(unknownReviewer, _ana, 3)
            });

            var reviews = await _service.GetForUserAsync(_ana);

            Assert.Equal(new[] { "Bojan", "Bojan", "Unknown" }, reviews.Select(r => r.FromUserName));
            Assert.Equal("Ristov", reviews[0].FromUserLastName);
            Assert.Equal("", reviews[2].FromUserLastName);
            await _users.Received(1).GetByIdAsync(_bojan);      // two reviews by Bojan, one lookup
        }
    }
}
