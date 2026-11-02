using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class RideRequestRepository : IRideRequestRepository
    {
        private readonly AppDbContext _context;

        public RideRequestRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<AcceptResult> TryAcceptAsync(Guid rideRequestId, Guid rideId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // each UPDATE locks its row and re-checks the condition, so a second accept running
            // at the same time waits and then finds the request no longer pending / no seat left
            var accepted = await _context.RideRequests
                .Where(r => r.Id == rideRequestId && r.Status == RideRequestStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, RideRequestStatus.Accepted));

            if (accepted == 0)
                return AcceptResult.NotPending; // disposing the transaction rolls it back

            var seatTaken = await _context.Rides
                .Where(r => r.Id == rideId && r.AvailableSeats > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.AvailableSeats, r => r.AvailableSeats - 1));

            if (seatTaken == 0)
                return AcceptResult.NoSeats;

            await transaction.CommitAsync();
            return AcceptResult.Accepted;
        }

        public async Task<bool> TryRejectAsync(Guid rideRequestId, Guid rideId, RideRequestStatus expected)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var changed = await _context.RideRequests
                .Where(r => r.Id == rideRequestId && r.Status == expected)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, RideRequestStatus.Rejected));

            if (changed == 0)
                return false;

            if (expected == RideRequestStatus.Accepted)
            {
                // give the seat back with an increment in the database, not from a possibly stale copy
                await _context.Rides
                    .Where(r => r.Id == rideId)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.AvailableSeats, r => r.AvailableSeats + 1));
            }

            await transaction.CommitAsync();
            return true;
        }

        public async Task<RideRequest?> GetByIdAsync(Guid id)
        {
            return await _context.RideRequests
                .Include(r => r.Ride)
                    .ThenInclude(r => r.FromCity)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.ToCity)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.Driver)
                 .Include(r => r.Ride)
                    .ThenInclude(r => r.Driver)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<RideRequest?> GetByRideAndPassengerAsync(Guid rideId, Guid passengerId)
        {
            return await _context.RideRequests
                .Include(r => r.Ride)
                .FirstOrDefaultAsync(r =>
                    r.RideId == rideId &&
                    r.PassengerId == passengerId);
        }

        public async Task<List<Guid>> GetAcceptedPassengerIds(Guid rideId)
        {
            return await _context.RideRequests
                .Where(r => r.RideId == rideId && r.Status == RideRequestStatus.Accepted)
                .Select(r => r.PassengerId)
                .ToListAsync();
        }

        public async Task<int> CountCompletedPassengerRidesAsync(Guid userId)
        {
            return await _context.RideRequests
                .Include(r => r.Ride)
                .CountAsync(r =>
                    r.PassengerId == userId &&
                    r.Status == RideRequestStatus.Accepted &&
                    r.Ride.Status == RideStatus.Completed);
        }

        public async Task AddAsync(RideRequest request)
        {
            await _context.RideRequests.AddAsync(request);
            await _context.SaveChangesAsync();
        }

        public async Task<List<RideRequest>> GetByPassengerIdAsync(Guid passengerId)
        {
            return await _context.RideRequests
                .Include(r => r.Ride)
                    .ThenInclude(r => r.FromCity)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.ToCity)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.ExternalPassengers)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.RideRequests)
                        .ThenInclude(rr => rr.Passenger)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.Driver)
                .Where(r => r.PassengerId == passengerId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<RideRequest>> GetByRideIdAsync(Guid rideId)
        {
            return await _context.RideRequests
                .Include(r => r.Passenger)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.FromCity)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.ToCity)
                .Include(r => r.Ride)
                    .ThenInclude(r => r.Driver)
                .Where(r => r.RideId == rideId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<RideRequest>> GetAcceptedPassengers(Guid rideId)
        {
            return await _context.RideRequests
                .Where(r =>
                    r.RideId == rideId &&
                    r.Status == RideRequestStatus.Accepted)
                .ToListAsync();
        }

        public async Task<int> CountAcceptedAsync(Guid rideId)
        {
            return await _context.RideRequests
                .Where(rr =>
                    rr.RideId == rideId &&
                    rr.Status == RideRequestStatus.Accepted)
                .CountAsync();
        }

        public async Task UpdateAsync(RideRequest request)
        {
            _context.RideRequests.Update(request);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAcceptedRequestAsync(Guid rideId, Guid passengerId)
        {
            return await _context.RideRequests
                .AnyAsync(rr =>
                    rr.RideId == rideId &&
                    rr.PassengerId == passengerId &&
                    rr.Status == RideRequestStatus.Accepted);
        }
    }
}