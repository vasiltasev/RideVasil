using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using RideVasil.Repositories.Data;
using RideVasil.Services.Interfaces;
using RideVasil.Web.Background;
using Testcontainers.PostgreSql;

namespace RideVasil.IntegrationTests.Infrastructure
{
    // Starts the REAL app (Program.cs) in memory, connected to a REAL PostgreSQL running in Docker.
    //
    // - WebApplicationFactory<Program> runs Program.cs and gives us an HttpClient that talks to it
    //   without a network (no port, no browser).
    // - Testcontainers starts a fresh "postgres" Docker container before the tests and deletes it
    //   afterwards, so the real ridevasildb on this computer is never touched.
    //
    // One factory is shared by all test classes (see ApiCollection), so PostgreSQL starts once per run.
    public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string JwtKey = "integration-test-signing-key-that-is-long-enough-0123456789";

        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

        // every email the app "sends" ends up here instead of in a real inbox
        public CapturingEmailSender Emails { get; } = new();

        // profile pictures go to a temporary folder that is deleted at the end
        public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), "ridevasil-it-" + Guid.NewGuid().ToString("N"));

        public string ConnectionString => _postgres.GetConnectionString();

        // runs once, before the first test
        public async Task InitializeAsync()
        {
            await _postgres.StartAsync();

            // the app does not migrate on startup, and SeedData (run at startup) needs the tables
            await using var db = NewDbContext();
            await db.Database.MigrateAsync();
        }

        // a DbContext straight to the test database, for setting up data and checking results
        public AppDbContext NewDbContext() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // not "Development": that would load the user-secrets with the real database password
            builder.UseEnvironment("Testing");

            // UseSetting (not ConfigureAppConfiguration): Program.cs checks these settings before
            // the app is built, and only UseSetting values are visible that early
            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
            builder.UseSetting("Jwt:Key", JwtKey);
            builder.UseSetting("Storage:UploadsPath", UploadsPath);

            builder.ConfigureTestServices(services =>
            {
                // the background jobs run on timers and would change data in the middle of a test
                foreach (var job in new[] { typeof(RideAutoFinishService), typeof(RideReminderService), typeof(SuspensionExpiryService) })
                {
                    var registration = services.Single(s => s.ServiceType == typeof(IHostedService) && s.ImplementationType == job);
                    services.Remove(registration);
                }

                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(Emails);
            });
        }

        // empties every table except the cities and the migration history, so each test starts clean
        public async Task ResetDatabaseAsync()
        {
            await using var db = NewDbContext();
            var tables = await db.Database.SqlQueryRaw<string>(
                "SELECT tablename AS \"Value\" FROM pg_tables WHERE schemaname = 'public' " +
                "AND tablename NOT IN ('Cities', '__EFMigrationsHistory')").ToListAsync();

            // EF warns about building SQL from strings (SQL injection). Safe here: the names come from
            // PostgreSQL's own table list, never from a user, and table names can't be SQL parameters.
#pragma warning disable EF1003
            await db.Database.ExecuteSqlRawAsync(
                "TRUNCATE " + string.Join(", ", tables.Select(t => $"\"{t}\"")) + " RESTART IDENTITY CASCADE");
#pragma warning restore EF1003

            Emails.Clear();
        }

        // runs once, after the last test
        async Task IAsyncLifetime.DisposeAsync()
        {
            await base.DisposeAsync();
            await _postgres.DisposeAsync();
            if (Directory.Exists(UploadsPath))
                Directory.Delete(UploadsPath, recursive: true);
        }
    }

    // all test classes share ONE ApiFactory and run one after another (they share one database)
    [CollectionDefinition(Name)]
    public class ApiCollection : ICollectionFixture<ApiFactory>
    {
        public const string Name = "api";
    }
}
