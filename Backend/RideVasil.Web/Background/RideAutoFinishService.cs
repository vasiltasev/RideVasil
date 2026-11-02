using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Background
{
    // Background job: once at startup and then every 15 minutes, finishes rides whose departure
    // was more than 6 hours ago and that the driver never completed (see RideService.FinishDepartedRidesAsync).
    public class RideAutoFinishService : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan GracePeriod = TimeSpan.FromHours(6);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RideAutoFinishService> _logger;

        public RideAutoFinishService(IServiceScopeFactory scopeFactory, ILogger<RideAutoFinishService> logger)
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
                    // the services are scoped (one DbContext per run), so make a scope for each run
                    using var scope = _scopeFactory.CreateScope();
                    var rideService = scope.ServiceProvider.GetRequiredService<IRideService>();

                    var changed = await rideService.FinishDepartedRidesAsync(GracePeriod);

                    if (changed > 0)
                        _logger.LogInformation("Auto-finished {Count} ride(s) that departed more than {Hours} hours ago", changed, GracePeriod.TotalHours);
                }
                catch (Exception ex)
                {
                    // never let one failed run stop the job; try again next time
                    _logger.LogError(ex, "Auto-finishing rides failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
