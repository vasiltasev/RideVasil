using RideVasil.Repositories.Interfaces;
using RideVasil.Services.Exceptions;

namespace RideVasil.Services.Helpers
{
    // Soft verification: unconfirmed users can browse, but these actions need a confirmed email
    // (creating a ride, requesting a seat, joining a waiting list).
    public static class EmailConfirmation
    {
        public const string Required =
            "Please confirm your email address first. Check your inbox, or press \"Resend email\" at the top of the page.";

        public static async Task EnsureConfirmedAsync(IUserRepository users, Guid userId)
        {
            var user = await users.GetByIdAsync(userId);

            if (user == null || !user.EmailConfirmed)
                throw new BadRequestException(Required);
        }
    }
}
