using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class RatingRepository : IRatingRepository
    {
        private readonly AppDbContext _context;

        public RatingRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Rating rating)
        {
            await _context.Ratings.AddAsync(rating);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Rating>> GetRatingsForUserAsync(Guid userId)
        {
            return await _context.Ratings
                .Where(r => r.ToUserId == userId)
                .ToListAsync();
        }
        public async Task<bool> ExistsAsync(Guid rideId, Guid fromUserId, Guid toUserId)
        {
            return await _context.Ratings
                .AnyAsync(r =>
                    r.RideId == rideId &&
                    r.FromUserId == fromUserId &&
                    r.ToUserId == toUserId);
        }
        public async Task<List<Rating>> GetForUserAsync(Guid userId)
        {
            return await _context.Ratings
                .Where(r => r.ToUserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }
    }
}
