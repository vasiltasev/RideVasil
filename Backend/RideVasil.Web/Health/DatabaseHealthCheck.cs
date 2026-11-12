using Microsoft.Extensions.Diagnostics.HealthChecks;
using RideVasil.Repositories.Data;

namespace RideVasil.Web.Health
{
    // "Can the app reach PostgreSQL?" Used by /health/ready, which Azure Container Apps calls to
    // decide whether to send visitors to this copy of the app, and which the deployment workflow
    // calls to confirm a new version works.
    public class DatabaseHealthCheck : IHealthCheck
    {
        private readonly AppDbContext _db;

        public DatabaseHealthCheck(AppDbContext db)
        {
            _db = db;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                // opens a connection and runs a tiny query; returns false instead of throwing when it can't
                return await _db.Database.CanConnectAsync(cancellationToken)
                    ? HealthCheckResult.Healthy()
                    : HealthCheckResult.Unhealthy("The database can't be reached");
            }
            catch (Exception ex)
            {
                // the reason goes to the logs only; the /health response is just one word
                return HealthCheckResult.Unhealthy("The database can't be reached", ex);
            }
        }
    }
}
