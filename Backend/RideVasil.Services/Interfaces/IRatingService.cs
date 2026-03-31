using RideVasil.Services.DTOs.Ratings;

namespace RideVasil.Services.Interfaces;

public interface IRatingService
{
    Task CreateAsync(CreateRatingRequest request, Guid userId);

    Task<List<RatingResponse>> GetForUserAsync(Guid userId);
    Task<double> GetAverageForUserAsync(Guid userId);


}
