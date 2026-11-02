using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Data;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Repositories.Implementations
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly AppDbContext _context;

        public RefreshTokenRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(RefreshToken token)
        {
            _context.RefreshTokens.Add(token);
            await _context.SaveChangesAsync();
        }

        public async Task<RefreshToken?> GetByHashAsync(string tokenHash)
        {
            return await _context.RefreshTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);
        }

        public async Task<bool> TryRevokeAsync(Guid tokenId)
        {
            // only one request can win this: the row is updated only while RevokedAt is still empty
            var changed = await _context.RefreshTokens
                .Where(t => t.Id == tokenId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));

            return changed == 1;
        }

        public async Task RevokeAllForUserAsync(Guid userId)
        {
            await _context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
        }

        public async Task DeleteOldForUserAsync(Guid userId)
        {
            var cutoff = DateTime.UtcNow.AddDays(-1);

            await _context.RefreshTokens
                .Where(t => t.UserId == userId && (t.ExpiresAt < DateTime.UtcNow || t.RevokedAt < cutoff))
                .ExecuteDeleteAsync();
        }
    }
}
