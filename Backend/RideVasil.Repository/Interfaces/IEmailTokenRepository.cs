using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;

namespace RideVasil.Repositories.Interfaces
{
    public interface IEmailTokenRepository
    {
        Task AddAsync(EmailToken token);

        Task<EmailToken?> GetByHashAsync(string tokenHash, EmailTokenPurpose purpose);

        // marks the link as used if it still is unused; false if another request used it first
        Task<bool> TryUseAsync(Guid tokenId);

        // a new link replaces the older ones (they stop working)
        Task InvalidateAllForUserAsync(Guid userId, EmailTokenPurpose purpose);

        // links of this kind the user received since the given time (resend limit)
        Task<int> CountSinceAsync(Guid userId, EmailTokenPurpose purpose, DateTime since);

        // the most recent link of this kind, or null (for "wait a minute before resending")
        Task<DateTime?> GetLastCreatedAtAsync(Guid userId, EmailTokenPurpose purpose);

        // housekeeping: removes the user's links that expired more than a day ago
        Task DeleteOldForUserAsync(Guid userId);
    }
}
