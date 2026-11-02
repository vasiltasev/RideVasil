using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshToken token);

        Task<RefreshToken?> GetByHashAsync(string tokenHash);

        // revokes the token if it is still active; false if it was already used/revoked meanwhile
        Task<bool> TryRevokeAsync(Guid tokenId);

        // logs the user out everywhere (e.g. after a password change)
        Task RevokeAllForUserAsync(Guid userId);

        // housekeeping: removes the user's tokens that expired or were revoked a while ago
        Task DeleteOldForUserAsync(Guid userId);
    }
}
