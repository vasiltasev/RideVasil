namespace RideVasil.Services.DTOs.Users;

// GET api/blocks: someone the current user blocked
public class BlockedUserResponse
{
    public Guid UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? ProfilePictureUrl { get; set; }

    public DateTime BlockedAt { get; set; }
}

// POST api/users/delete-account
public class DeleteAccountRequest
{
    // the current password, so nobody can delete the account from an unlocked device
    public string Password { get; set; } = string.Empty;
}
