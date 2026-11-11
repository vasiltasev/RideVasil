using RideVasil.Domain.Enums;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;

namespace RideVasil.Tests.Fakes
{
    // A FAKE (not a mock): a small but WORKING repository that keeps the email links in a list
    // instead of the database. Saving a link and finding it again by its hash really works,
    // so tests can follow the whole story: email sent -> link clicked -> clicked again.
    //
    // Mock vs fake: a mock is TOLD what to answer for each call; a fake behaves like the real
    // thing, just simplified. Both are "test doubles".
    public class FakeEmailTokenRepository : IEmailTokenRepository
    {
        private readonly TimeProvider _time;

        public FakeEmailTokenRepository(TimeProvider time) => _time = time;

        // everything "in the database", so tests can look at it
        public List<EmailToken> Tokens { get; } = new();

        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        public Task AddAsync(EmailToken token)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<EmailToken?> GetByHashAsync(string tokenHash, EmailTokenPurpose purpose) =>
            Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash && t.Purpose == purpose));

        public Task<bool> TryUseAsync(Guid tokenId)
        {
            var token = Tokens.FirstOrDefault(t => t.Id == tokenId && t.UsedAt == null);
            if (token == null) return Task.FromResult(false);

            token.UsedAt = UtcNow;
            return Task.FromResult(true);
        }

        public Task InvalidateAllForUserAsync(Guid userId, EmailTokenPurpose purpose)
        {
            foreach (var token in Tokens.Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null))
                token.UsedAt = UtcNow;
            return Task.CompletedTask;
        }

        public Task<int> CountSinceAsync(Guid userId, EmailTokenPurpose purpose, DateTime since) =>
            Task.FromResult(Tokens.Count(t => t.UserId == userId && t.Purpose == purpose && t.CreatedAt >= since));

        public Task<DateTime?> GetLastCreatedAtAsync(Guid userId, EmailTokenPurpose purpose) =>
            Task.FromResult(Tokens.Where(t => t.UserId == userId && t.Purpose == purpose)
                .OrderByDescending(t => t.CreatedAt).Select(t => (DateTime?)t.CreatedAt).FirstOrDefault());

        public Task DeleteOldForUserAsync(Guid userId)
        {
            Tokens.RemoveAll(t => t.UserId == userId && t.ExpiresAt < UtcNow.AddDays(-1));
            return Task.CompletedTask;
        }
    }
}
