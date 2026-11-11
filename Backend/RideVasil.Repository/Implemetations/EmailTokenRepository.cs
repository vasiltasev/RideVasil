using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class EmailTokenRepository : IEmailTokenRepository
    {
        private readonly AppDbContext _context;

        public EmailTokenRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(EmailToken token)
        {
            _context.EmailTokens.Add(token);
            await _context.SaveChangesAsync();
        }

        public async Task<EmailToken?> GetByHashAsync(string tokenHash, EmailTokenPurpose purpose)
        {
            return await _context.EmailTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.Purpose == purpose);
        }

        public async Task<bool> TryUseAsync(Guid tokenId)
        {
            // only one request can win: the row changes only while UsedAt is still empty
            var changed = await _context.EmailTokens
                .Where(t => t.Id == tokenId && t.UsedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, DateTime.UtcNow));

            return changed == 1;
        }

        public async Task InvalidateAllForUserAsync(Guid userId, EmailTokenPurpose purpose)
        {
            await _context.EmailTokens
                .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, DateTime.UtcNow));
        }

        public async Task<int> CountSinceAsync(Guid userId, EmailTokenPurpose purpose, DateTime since)
        {
            return await _context.EmailTokens
                .CountAsync(t => t.UserId == userId && t.Purpose == purpose && t.CreatedAt >= since);
        }

        public async Task<DateTime?> GetLastCreatedAtAsync(Guid userId, EmailTokenPurpose purpose)
        {
            return await _context.EmailTokens
                .Where(t => t.UserId == userId && t.Purpose == purpose)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => (DateTime?)t.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public async Task DeleteOldForUserAsync(Guid userId)
        {
            var cutoff = DateTime.UtcNow.AddDays(-1);

            await _context.EmailTokens
                .Where(t => t.UserId == userId && t.ExpiresAt < cutoff)
                .ExecuteDeleteAsync();
        }
    }
}
