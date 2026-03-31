using System;
using System.Collections.Generic;
using System.Text;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface IRatingRepository
    {
        Task AddAsync(Rating rating);
        Task<List<Rating>> GetRatingsForUserAsync(Guid userId);
        Task<bool> ExistsAsync(Guid rideId, Guid fromUserId, Guid toUserId);
        Task<List<Rating>> GetForUserAsync(Guid userId);

    }
}
