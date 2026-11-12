using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RideVasil.Repositories.Data;
using RideVasil.Web.Health;

namespace RideVasil.Tests.Health
{
    // The "database down" case of the health check. (The integration tests cover the healthy case
    // against a real PostgreSQL; this case can't be an integration test, because the app needs the
    // database to even start.) Port 1 on this machine has nothing listening, so the connection is
    // refused at once, like a database that is down.
    public class DatabaseHealthCheckTests
    {
        [Fact]
        public async Task An_unreachable_database_is_reported_as_unhealthy()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql("Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=3")
                .Options;
            await using var db = new AppDbContext(options);
            var check = new DatabaseHealthCheck(db);

            var result = await check.CheckHealthAsync(new HealthCheckContext
            {
                Registration = new HealthCheckRegistration("database", check, HealthStatus.Unhealthy, null)
            });

            Assert.Equal(HealthStatus.Unhealthy, result.Status);
            Assert.Equal("The database can't be reached", result.Description);
        }
    }
}
