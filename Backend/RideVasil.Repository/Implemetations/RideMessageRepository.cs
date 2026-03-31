using Microsoft.EntityFrameworkCore;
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
}