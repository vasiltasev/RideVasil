using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Email
{
    // Sends email through Brevo's transactional email API:
    // POST https://api.brevo.com/v3/smtp/email with the API key in the "api-key" header.
    // The HttpClient comes from Program.cs (AddHttpClient), which sets the base address and timeout.
    public class BrevoEmailSender : IEmailSender
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _fromAddress;
        private readonly string _fromName;

        public BrevoEmailSender(HttpClient http, IConfiguration configuration)
        {
            _http = http;
            _apiKey = configuration["Brevo:ApiKey"] ?? "";
            _fromAddress = configuration["Email:FromAddress"] ?? "";
            _fromName = configuration["Email:FromName"] ?? "Ride Fixer";
        }

        public async Task SendAsync(string toEmail, string toName, string subject, string html, string text)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email")
            {
                Content = JsonContent.Create(new
                {
                    sender = new { name = _fromName, email = _fromAddress },
                    to = new[] { new { email = toEmail, name = toName } },
                    subject,
                    htmlContent = html,
                    textContent = text
                })
            };
            request.Headers.Add("api-key", _apiKey);
            request.Headers.Add("accept", "application/json");

            using var response = await _http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                // Brevo explains the problem in the body (e.g. unverified sender, unauthorised IP)
                var body = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Brevo refused the email ({(int)response.StatusCode}): {body}");
            }
        }
    }
}
