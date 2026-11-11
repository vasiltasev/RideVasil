using Microsoft.Extensions.Logging;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Email
{
    // Used when no Brevo:ApiKey is set: nothing is sent, the email (with its link) is written
    // to the backend's console instead, so the app can be developed and tested without Brevo.
    public class ConsoleEmailSender : IEmailSender
    {
        private readonly ILogger<ConsoleEmailSender> _logger;

        public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(string toEmail, string toName, string subject, string html, string text)
        {
            _logger.LogWarning("EMAIL NOT SENT (no Brevo:ApiKey). To: {To} | Subject: {Subject}\n{Text}", toEmail, subject, text);
            return Task.CompletedTask;
        }
    }
}
