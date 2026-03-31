using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class CityRepository : ICityRepository
    {
        private readonly AppDbContext _context;

        public CityRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<City>> GetAllAsync()
        {
            return await _context.Cities.ToListAsync();
        }

        public async Task<City?> GetByIdAsync(int id)
        {
            return await _context.Cities
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<City>> SearchCitiesAsync(string query)
        {
            return await _context.Cities
                .AsNoTracking()
                .Where(c => EF.Functions.ILike(c.Name, $"%{query}%"))
                .OrderBy(c => c.Name)
                .Take(10)
                .ToListAsync();
        }
    }
}
