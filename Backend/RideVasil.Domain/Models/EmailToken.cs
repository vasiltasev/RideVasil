using RideVasil.Domain.Enums;

namespace RideVasil.Domain.Models
{
    // A one-time link sent by email ("Confirm your email" or "Reset your password").
    // Like refresh tokens, only a SHA-256 hash of the token is stored, so a database leak
    // doesn't give anyone working links. Each link works once and expires.
    public class EmailToken
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public EmailTokenPurpose Purpose { get; set; }

        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }

        // set when the link was used, or replaced by a newer link
        public DateTime? UsedAt { get; set; }

        public User User { get; set; } = null!;
    }
}
