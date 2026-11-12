using System.Net;
using RideVasil.IntegrationTests.Infrastructure;

namespace RideVasil.IntegrationTests.Tests
{
    // The health URLs Azure Container Apps and the deployment workflow call. They must work without
    // a login and say only one word, because anyone on the internet can call them.
    public class HealthTests : IntegrationTest
    {
        public HealthTests(ApiFactory factory) : base(factory) { }

        [Theory]
        [InlineData("/health/live")]
        [InlineData("/health/ready")]   // includes the real database check against PostgreSQL
        public async Task The_health_urls_answer_Healthy_without_a_login(string url)
        {
            var response = await NewClient().GetAsync(url);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task The_health_answer_is_plain_text_without_details()
        {
            var response = await NewClient().GetAsync("/health/ready");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
            Assert.DoesNotContain("database", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Host=", body);
        }
    }
}
