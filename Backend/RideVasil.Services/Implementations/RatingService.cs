using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Implemetations;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Ratings;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations;

public class RatingService : IRatingService
{
    // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
    private readonly TimeProvider _time;
    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    private readonly IRatingRepository _ratingRepository;
    private readonly IRideRepository _rideRepository;
    private readonly IRideRequestRepository _rideRequestRepository;
    private readonly IUserRepository _userRepository;

    public RatingService(
    IRatingRepository ratingRepository,
    IRideRepository rideRepository,
    IRideRequestRepository rideRequestRepository,
    IUserRepository userRepository,
    TimeProvider time)
    {
        _time = time;
        _ratingRepository = ratingRepository;
        _rideRepository = rideRepository;
        _rideRequestRepository = rideRequestRepository;
        _userRepository = userRepository;
    }

    public async Task CreateAsync(CreateRatingRequest request, Guid userId)
    {
        if (request.Score < 1 || request.Score > 5)
            throw new BadRequestException("Score must be between 1 and 5");

        request.Comment = InputRules.OptionalText(request.Comment, InputRules.RatingCommentMax, "Comment");

        var ride = await _rideRepository.GetByIdAsync(request.RideId);

        if (ride == null)
            throw new NotFoundException("Ride not found");

        if (ride.Status != RideStatus.Completed)
            throw new BadRequestException("Ratings allowed only for completed rides");

        var isDriver = ride.DriverId == userId;

        var isPassenger = await _rideRequestRepository
            .ExistsAcceptedRequestAsync(request.RideId, userId);

        if (!isDriver && !isPassenger)
            throw new BadRequestException("You did not participate in this ride");

        var ratedUserIsDriver = ride.DriverId == request.ToUserId;

        var ratedUserIsPassenger = await _rideRequestRepository
            .ExistsAcceptedRequestAsync(request.RideId, request.ToUserId);

        if (!ratedUserIsDriver && !ratedUserIsPassenger)
            throw new BadRequestException("Rated user did not participate in this ride");


        if (request.ToUserId == userId)
            throw new BadRequestException("You cannot rate yourself");

        var alreadyRated = await _ratingRepository
            .ExistsAsync(request.RideId, userId, request.ToUserId);

        if (alreadyRated)
            throw new BadRequestException("You already rated this user");

        var rating = new Rating
        {
            Id = Guid.NewGuid(),
            RideId = request.RideId,
            FromUserId = userId,
            ToUserId = request.ToUserId,
            Score = request.Score,
            Comment = request.Comment,
            CreatedAt = UtcNow
        };

        await _ratingRepository.AddAsync(rating);
    }
    public async Task<List<RatingResponse>> GetForUserAsync(Guid userId)
    {
        var ratings = await _ratingRepository.GetForUserAsync(userId);

        // look up each reviewer once so the reviews page can show who wrote them
        var reviewers = new Dictionary<Guid, User?>();
        foreach (var fromUserId in ratings.Select(r => r.FromUserId).Distinct())
            reviewers[fromUserId] = await _userRepository.GetByIdAsync(fromUserId);

        return ratings.Select(r => new RatingResponse
        {
            Id = r.Id,
            RideId = r.RideId,
            FromUserId = r.FromUserId,
            FromUserName = reviewers[r.FromUserId]?.Name ?? "Unknown",
            FromUserLastName = reviewers[r.FromUserId]?.LastName ?? "",
            FromUserProfilePictureUrl = reviewers[r.FromUserId]?.ProfilePictureUrl,
            ToUserId = r.ToUserId,
            Score = r.Score,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt
        }).ToList();
    }
    public async Task<double> GetAverageForUserAsync(Guid userId)
    {
        var ratings = await _ratingRepository.GetForUserAsync(userId);

        if (ratings.Count == 0)
            return 0;

        return ratings.Average(r => r.Score);
    }


}
