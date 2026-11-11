using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using RideVasil.Services.Interfaces;

namespace RideVasil.IntegrationTests.Infrastructure
{
    // Replaces the real email sender: keeps every email in memory so a test can read it,
    // e.g. take the confirmation link out of the "Confirm your email" email and use it.
    public class CapturingEmailSender : IEmailSender
    {
        public record SentEmail(string To, string Subject, string Text)
        {
            // the token from a link like http://localhost:5173/confirm-email?token=ABC123
            public string Token => Regex.Match(Text, @"token=([0-9A-F]+)").Groups[1].Value;
        }

        private readonly ConcurrentQueue<SentEmail> _sent = new();

        public Task SendAsync(string toEmail, string toName, string subject, string html, string text)
        {
            _sent.Enqueue(new SentEmail(toEmail, subject, text));
            return Task.CompletedTask;
        }

        public void Clear() => _sent.Clear();

        // the app sends emails in the background (Task.Run), so wait for them instead of checking at once
        public async Task<SentEmail> WaitForAsync(string to, string subjectContains)
        {
            for (var i = 0; i < 100; i++)
            {
                var email = _sent.FirstOrDefault(e => e.To == to && e.Subject.Contains(subjectContains));
                if (email != null)
                    return email;
                await Task.Delay(50);
            }

            throw new TimeoutException($"No email to {to} with subject containing '{subjectContains}' was sent");
        }
    }
}
