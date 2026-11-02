using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;
public class RideMessageRepository : IRideMessageRepository
{
    private readonly AppDbContext _context;

    public RideMessageRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<RideMessage>> GetRideMessagesAsync(Guid rideId)
    {
        return await _context.RideMessages
            .Include(m => m.Sender)
            .Where(m => m.RideId == rideId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(RideMessage message)
    {
        _context.RideMessages.Add(message);
        await _context.SaveChangesAsync();
    }

    public async Task<List<(Guid RideId, bool AsDriver, int Count)>> GetUnreadCountsAsync(Guid userId)
    {
        var now = DateTime.UtcNow;

        // the same chats the pages show: drivers see every active ride of theirs (My rides),
        // passengers see active rides they were accepted on that haven't departed yet (Upcoming rides)
        var rows = await _context.Rides
            .AsNoTracking()
            .Where(r => r.Status == RideStatus.Active &&
                (r.DriverId == userId ||
                 (r.DepartureTime > now && r.RideRequests.Any(rr =>
                     rr.PassengerId == userId && rr.Status == RideRequestStatus.Accepted))))
            .Select(r => new
            {
                RideId = r.Id,
                AsDriver = r.DriverId == userId,
                // other people's messages newer than the user's last read time (all of them if never read)
                Count = r.Messages.Count(m =>
                    m.SenderId != userId &&
                    !_context.RideChatReads.Any(cr =>
                        cr.UserId == userId && cr.RideId == r.Id && cr.LastReadAt >= m.CreatedAt))
            })
            .Where(x => x.Count > 0)
            .ToListAsync();

        return rows.Select(x => (x.RideId, x.AsDriver, x.Count)).ToList();
    }

    public async Task MarkReadAsync(Guid userId, Guid rideId, DateTime readAt)
    {
        // insert or update in one statement, so two tabs reading at the same time can't collide
        await _context.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ""RideChatReads"" (""UserId"", ""RideId"", ""LastReadAt"")
            VALUES ({userId}, {rideId}, {readAt})
            ON CONFLICT (""UserId"", ""RideId"")
            DO UPDATE SET ""LastReadAt"" = GREATEST(""RideChatReads"".""LastReadAt"", EXCLUDED.""LastReadAt"")");
    }
}