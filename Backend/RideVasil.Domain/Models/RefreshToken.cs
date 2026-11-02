namespace RideVasil.Domain.Models
{
    // A long-lived token the frontend uses to get a new login (JWT) when the old one expires.
    // Only a SHA-256 hash is stored, so a database leak doesn't expose usable tokens.
    // Each token works once: refreshing revokes it and issues a new one.
    public class RefreshToken
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }

        // set when the token was used, the user logged out, or the password changed
        public DateTime? RevokedAt { get; set; }

        public User User { get; set; } = null!;
    }
}
