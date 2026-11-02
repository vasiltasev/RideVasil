using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class SavedCarRepository : ISavedCarRepository
    {
        private readonly AppDbContext _context;

        public SavedCarRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<SavedCar>> GetForUserAsync(Guid userId)
        {
            return await _context.SavedCars
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.IsDefault)
                .ThenByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<SavedCar?> GetAsync(Guid carId, Guid userId)
        {
            return await _context.SavedCars.FirstOrDefaultAsync(c => c.Id == carId && c.UserId == userId);
        }

        public async Task AddAsync(SavedCar car)
        {
            _context.SavedCars.Add(car);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(SavedCar car)
        {
            _context.SavedCars.Update(car);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid carId, Guid userId)
        {
            return await _context.SavedCars
                .Where(c => c.Id == carId && c.UserId == userId)
                .ExecuteDeleteAsync() == 1;
        }

        public async Task SetDefaultAsync(Guid carId, Guid userId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // clear the old default first: the database allows only one default car per user
            await _context.SavedCars
                .Where(c => c.UserId == userId && c.IsDefault && c.Id != carId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsDefault, false));

            await _context.SavedCars
                .Where(c => c.Id == carId && c.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsDefault, true));

            await transaction.CommitAsync();
        }
    }
}
