using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using RideVasil.Services.Interfaces;

namespace RideVasil.Tests.Fakes
{
    // Instead of sending emails, keeps them in a list so tests can read them (and the link inside).
    public class FakeEmailSender : IEmailSender
    {
        public record SentEmail(string To, string Subject, string Html, string Text)
        {
            // the token from the link in the email, e.g. .../confirm-email?token=ABC123
            public string Token => Regex.Match(Text, @"token=([0-9A-F]+)").Groups[1].Value;
        }

        // thread-safe: the password-reset email is sent from a background task
        private readonly ConcurrentQueue<SentEmail> _sent = new();

        public IReadOnlyList<SentEmail> Sent => _sent.ToList();

        public Task SendAsync(string toEmail, string toName, string subject, string html, string text)
        {
            _sent.Enqueue(new SentEmail(toEmail, subject, html, text));
            return Task.CompletedTask;
        }

        // The password-reset email is sent in the background (Task.Run), so it can arrive a moment
        // after the method returns. Waits up to 2 seconds for the expected number of emails.
        public async Task<IReadOnlyList<SentEmail>> WaitForAsync(int count)
        {
            for (var i = 0; i < 100 && _sent.Count < count; i++)
                await Task.Delay(20);

            return Sent;
        }
    }
}
