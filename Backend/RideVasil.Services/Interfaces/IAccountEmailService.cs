using RideVasil.Domain.Models;

namespace RideVasil.Services.Interfaces
{
    // "Confirm your email" and "Forgot password" links
    public interface IAccountEmailService
    {
        // right after registering; never throws (a failed email must not undo the registration)
        Task SendConfirmationToNewUserAsync(User user);

        // the "Resend email" button; returns the message to show
        Task<string> ResendConfirmationAsync(Guid userId);

        Task ConfirmEmailAsync(string token);

        // always succeeds the same way, so it never reveals whether an email is registered
        Task RequestPasswordResetAsync(string email);

        Task ResetPasswordAsync(string token, string newPassword);

        // an admin's message to one user, by email (in the background; never throws)
        Task SendAdminMessageAsync(User user, string message, string? link);
    }
}
