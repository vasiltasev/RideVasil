namespace RideVasil.Services.Interfaces
{
    // Sends one email. Program.cs picks the implementation:
    // BrevoEmailSender when Brevo:ApiKey is set, otherwise ConsoleEmailSender (development).
    public interface IEmailSender
    {
        Task SendAsync(string toEmail, string toName, string subject, string html, string text);
    }
}
