using RideVasil.Domain.Models;

namespace RideVasil.Services.Interfaces
{
    // Closes (anonymizes) an account. Used when the admin deletes a user and when a user
    // deletes their own account, so both behave exactly the same.
    public interface IAccountClosureService
    {
        // returns the old profile picture URL so the caller can delete the file
        Task<string?> CloseAccountAsync(User user);
    }
}
