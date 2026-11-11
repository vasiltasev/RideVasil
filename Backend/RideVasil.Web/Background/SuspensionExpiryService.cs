using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Background
{
    // Background job: every 5 minutes, lifts temporary suspensions that have ended
    // (the user gets a notification; see AdminService.LiftExpiredSuspensionsAsync).
    public class SuspensionExpiryService : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SuspensionExpiryService> _logger;

        public SuspensionExpiryService(IServiceScopeFactory scopeFactory, ILogger<SuspensionExpiryService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(CheckInterval);

            do
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var adminService = scope.ServiceProvider.GetRequiredService<IAdminService>();

                    var lifted = await adminService.LiftExpiredSuspensionsAsync();

                    if (lifted > 0)
                        _logger.LogInformation("Lifted {Count} temporary suspension(s)", lifted);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lifting temporary suspensions failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
