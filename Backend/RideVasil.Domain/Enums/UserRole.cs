namespace RideVasil.Domain.Enums
{
    // User = a normal account (drives / rides / chats / rates).
    // Admin = a separate account that only manages the app; it can't post or join rides.
    // The names are also the JWT role values ("User", "Admin").
    public enum UserRole
    {
        User = 0,
        Admin = 1
    }
}
