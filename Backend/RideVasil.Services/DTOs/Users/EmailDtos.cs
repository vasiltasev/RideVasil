namespace RideVasil.Services.DTOs.Users
{
    public class ConfirmEmailRequest
    {
        public string Token { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordRequest
    {
        public string Token { get; set; } = string.Empty;

        public string NewPassword { get; set; } = string.Empty;
    }

    // a short message for the frontend to show
    public class MessageResponse
    {
        public string Message { get; set; } = string.Empty;
    }
}
