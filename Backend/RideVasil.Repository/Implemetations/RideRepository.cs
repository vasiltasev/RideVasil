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
    DateTime? departureFromUtc,
    DateTime? departureToUtc,
    RideStatus? status,
    int? driverGender,
    string? sortBy,
    string? sortOrder,// NEW
    int? minSeats,
    decimal? maxPrice,
    double? minDriverRating,
    int page,
    int pageSize,
    Guid? viewerId = null)
        {
            var query = _context.Rides
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.Driver)
                .Include(r => r.ExternalPassengers)
                .AsQueryable();

            // Only rides that haven't departed yet
            query = query.Where(r => r.DepartureTime > DateTime.UtcNow);

            // rides of suspended or deleted accounts are not offered to anyone
            query = query.Where(r => !r.Driver.IsSuspended && !r.Driver.IsDeleted);

            // blocks work both ways: hide rides whose driver or accepted passengers have a block with the searcher
            if (viewerId.HasValue)
            {
                var viewer = viewerId.Value;
                query = query.Where(r => !_context.UserBlocks.Any(b =>
                    (b.BlockerId == viewer && (b.BlockedId == r.DriverId ||
                        r.RideRequests.Any(rr => rr.PassengerId == b.BlockedId && rr.Status == RideRequestStatus.Accepted))) ||
                    (b.BlockedId == viewer && (b.BlockerId == r.DriverId ||
                        r.RideRequests.Any(rr => rr.PassengerId == b.BlockerId && rr.Status == RideRequestStatus.Accepted)))));
            }

            // Status
            if (status.HasValue)
                query = query.Where(r => r.Status == RideStatus.Active);

            // From city
            if (fromCityId > 0)
                query = query.Where(r => r.FromCityId == fromCityId);

            // To city
            if (toCityId > 0)
                query = query.Where(r => r.ToCityId == toCityId);

            // Date filtering: the service passes the UTC start and end of the local day the user picked
            if (departureFromUtc.HasValue && departureToUtc.HasValue)
            {
                var from = departureFromUtc.Value;
                var to = departureToUtc.Value;

                query = query.Where(r =>
                    r.DepartureTime >= from &&
                    r.DepartureTime < to);
            }

            

            // Driver gender filter
            if (driverGender.HasValue)
                query = query.Where(r => (int)r.Driver.Gender == driverGender.Value);

            // Minimum seats left
            if (minSeats.HasValue)
                query = query.Where(r => r.AvailableSeats >= minSeats.Value);

            // Maximum price per seat
            if (maxPrice.HasValue)
                query = query.Where(r => r.PricePerSeat <= maxPrice.Value);

            // Driver's average rating (drivers without ratings are excluded when this filter is used)
            if (minDriverRating.HasValue)
                query = query.Where(r => _context.Ratings
                    .Where(rt => rt.ToUserId == r.DriverId)
                    .Average(rt => (double?)rt.Score) >= minDriverRating.Value);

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

        public async Task<List<Ride>> GetUnfinishedDepartedBeforeAsync(DateTime cutoff)
        {
            return await _context.Rides
                .AsNoTracking()
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.ExternalPassengers)
                .Include(r => r.RideRequests)
                .Where(r =>
                    (r.Status == RideStatus.Created || r.Status == RideStatus.Active) &&
                    r.DepartureTime < cutoff)
                .ToListAsync();
        }

        public async Task<bool> TryChangeStatusAsync(Guid rideId, RideStatus expected, RideStatus newStatus)
        {
            var changed = await _context.Rides
                .Where(r => r.Id == rideId && r.Status == expected)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, newStatus));

            return changed == 1;
        }

        public async Task AddAsync(Ride ride)
        {
            await _context.Rides.AddAsync(ride);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Ride ride)
        {
            _context.Rides.Update(ride);

            // seats change only through atomic updates (accept / cancel / SetAvailableSeatsAsync);
            // never write them from this copy, which may be older than a seat change made meanwhile
            _context.Entry(ride).Property(r => r.AvailableSeats).IsModified = false;

            await _context.SaveChangesAsync();
        }

        public async Task<int?> GetCurrentSeatsAsync(Guid rideId)
        {
            return await _context.Rides
                .AsNoTracking()
                .Where(r => r.Id == rideId)
                .Select(r => (int?)r.AvailableSeats)
                .FirstOrDefaultAsync();
        }

        public async Task SetAvailableSeatsAsync(Guid rideId, int seats)
        {
            await _context.Rides
                .Where(r => r.Id == rideId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.AvailableSeats, seats));
        }

        public async Task<List<Ride>> GetActiveDepartingBetweenAsync(DateTime from, DateTime to)
        {
            return await _context.Rides
                .AsNoTracking()
                .Include(r => r.FromCity)
                .Include(r => r.ToCity)
                .Include(r => r.RideRequests)
                .Where(r => r.Status == RideStatus.Active && r.DepartureTime > from && r.DepartureTime <= to)
                .ToListAsync();
        }
    }
}
