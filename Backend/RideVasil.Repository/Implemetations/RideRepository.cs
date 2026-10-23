using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;
using System.Globalization;

namespace RideVasil.Repositories.Implementations
{
    public class RideRepository : IRideRepository
    {
        private readonly AppDbContext _context;

        public RideRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Ride?> GetByIdAsync(Guid id)
        {
            return await _context.Rides
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.Driver)
                .Include(r => r.ExternalPassengers)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<List<Ride>> GetByDriverIdAsync(Guid driverId)
        {
            return await _context.Rides
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.Driver)
                .Include(r => r.ExternalPassengers)
                .Where(r => r.DriverId == driverId)
                .ToListAsync();
        }

        public async Task<List<Ride>> SearchAsync(
    int fromCityId,
    int toCityId,
    DateTime? departureDate,
    RideStatus? status,
    int? driverGender,
    string? sortBy,
    string? sortOrder,// NEW
    int page,
    int pageSize)
        {
            var query = _context.Rides
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.Driver)
                .Include(r => r.ExternalPassengers)
                .AsQueryable();

            // Only rides that haven't departed yet
            query = query.Where(r => r.DepartureTime > DateTime.UtcNow);

            // Status
            if (status.HasValue)
                query = query.Where(r => r.Status == RideStatus.Active);

            // From city
            if (fromCityId > 0)
                query = query.Where(r => r.FromCityId == fromCityId);

            // To city
            if (toCityId > 0)
                query = query.Where(r => r.ToCityId == toCityId);

            // Date filtering
            if (departureDate.HasValue)
            {
                var date = departureDate.Value.Date;
                var nextDate = date.AddDays(1);

                query = query.Where(r =>
                    r.DepartureTime >= date &&
                    r.DepartureTime < nextDate);
            }

            

            // Driver gender filter
            if (driverGender.HasValue)
                query = query.Where(r => (int)r.Driver.Gender == driverGender.Value);

            // SORTING
            if (!string.IsNullOrEmpty(sortBy))
            {
                if (sortBy == "price")
                {
                    query = sortOrder == "desc"
                        ? query.OrderByDescending(r => r.PricePerSeat)
                        : query.OrderBy(r => r.PricePerSeat);
                }
                else if (sortBy == "departure")
                {
                    query = sortOrder == "desc"
                        ? query.OrderByDescending(r => r.DepartureTime)
                        : query.OrderBy(r => r.DepartureTime);
                }
            }
            else
            {
                query = query.OrderBy(r => r.DepartureTime);
            }

            query = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize);

            return await query.ToListAsync();
        }

        public async Task<List<Ride>> GetCompletedRidesForUserAsync(Guid userId)
        {
            return await _context.Rides
                .Include(r => r.Driver)
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.ExternalPassengers)
                .Include(r => r.RideRequests)
                    .ThenInclude(rr => rr.Passenger)
                .Where(r =>
                    r.Status == RideStatus.Completed &&
                    (
                        r.DriverId == userId ||
                        r.RideRequests.Any(rr =>
                            rr.PassengerId == userId &&
                            rr.Status == RideRequestStatus.Accepted)
                    )
                )
                .OrderByDescending(r => r.DepartureTime)
                .ToListAsync();
        }


        public async Task<int> CountCompletedDriverRidesAsync(Guid driverId)
        {
            return await _context.Rides
                .CountAsync(r => r.DriverId == driverId && r.Status == RideStatus.Completed);
        }

        public async Task<List<Ride>> GetUpcomingForPassengerAsync(Guid passengerId)
        {
            return await _context.RideRequests
                .AsNoTracking()
                .Include(rr => rr.Ride)
                    .ThenInclude(r => r.FromCity)
                .Include(rr => rr.Ride)
                    .ThenInclude(r => r.ToCity)
                .Include(rr => rr.Ride)
                    .ThenInclude(r => r.Driver)
                .Include(rr => rr.Ride)
                    .ThenInclude(r => r.ExternalPassengers)
                .Include(rr => rr.Ride)
                    .ThenInclude(r => r.RideRequests)
                        .ThenInclude(rq => rq.Passenger)
                .Where(rr =>
                    rr.PassengerId == passengerId &&
                    rr.Status == RideRequestStatus.Accepted &&
                    rr.Ride.Status == RideStatus.Active &&
                    rr.Ride.DepartureTime > DateTime.UtcNow)
                .OrderBy(rr => rr.Ride.DepartureTime)
                .Select(rr => rr.Ride)
                .Distinct()
                .ToListAsync();
        }


        public async Task<List<Rating>> GetForUserAsync(Guid userId)
        {
            return await _context.Ratings
                .Where(r => r.ToUserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task AddAsync(Ride ride)
        {
            await _context.Rides.AddAsync(ride);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Ride ride)
        {
            _context.Rides.Update(ride);
            await _context.SaveChangesAsync();
        }
    }
}
