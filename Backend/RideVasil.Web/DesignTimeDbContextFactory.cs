using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using RideVasil.Repositories.Data;

namespace RideVasil.Web
{
    // Used only by EF Core's tools ("dotnet ef migrations add", "dotnet ef database update" and the
    // migration bundle), never by the running app. It tells EF how to create the database context
    // WITHOUT starting the whole app: Program.cs needs a JWT key, an uploads folder and more, which
    // a migration step shouldn't need.
    //
    // The connection string comes from the same places the app reads it (appsettings.json, your
    // user-secrets, environment variables). The migration bundle replaces it with --connection.
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddUserSecrets(typeof(DesignTimeDbContextFactory).Assembly, optional: true)
                .AddEnvironmentVariables()
                .Build();

            // when building the bundle there is no real connection string; it isn't used then
            var connectionString = configuration.GetConnectionString("DefaultConnection") is { Length: > 0 } configured
                ? configured
                : "Host=localhost;Database=design-time-placeholder";

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            return new AppDbContext(options);
        }
    }
}
