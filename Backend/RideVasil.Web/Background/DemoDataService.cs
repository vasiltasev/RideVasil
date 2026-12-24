using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Background
{
    // Background job, only when Demo:Enabled is true. Every 5 seconds it accepts seat requests on
    // rides of the made-up drivers (10 seconds after the request); every 5 minutes it checks whether
    // the demo data is from today and rebuilds it if not. Program.cs also checks that at startup.
    public class DemoDataService : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan AcceptAfter = TimeSpan.FromSeconds(10);
        private const int RefreshEveryNthCheck = 60;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DemoDataService> _logger;

        public DemoDataService(IServiceScopeFactory scopeFactory, ILogger<DemoDataService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(CheckInterval);

            for (var check = 1; await timer.WaitForNextTickAsync(stoppingToken); check++)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var demo = scope.ServiceProvider.GetRequiredService<IDemoService>();

                    if (check % RefreshEveryNthCheck == 0 && await demo.RefreshIfNeededAsync())
                        _logger.LogInformation("Demo data refreshed");

                    await demo.AcceptWaitingRequestsAsync(AcceptAfter);
                }
                catch (Exception ex)
                {
                    // never let one failed run stop the job; try again next time
                    _logger.LogError(ex, "The demo job failed");
                }
            }
        }
    }
}
