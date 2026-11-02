using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Background
{
    // Background job: every 5 minutes, reminds the driver and accepted passengers of rides
    // leaving within the next 2 hours (once per person and ride; see RideService.SendDepartureRemindersAsync).
    public class RideReminderService : BackgroundService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan RemindBefore = TimeSpan.FromHours(2);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RideReminderService> _logger;

        public RideReminderService(IServiceScopeFactory scopeFactory, ILogger<RideReminderService> logger)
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
                    var rideService = scope.ServiceProvider.GetRequiredService<IRideService>();

                    var sent = await rideService.SendDepartureRemindersAsync(RemindBefore);

                    if (sent > 0)
                        _logger.LogInformation("Sent {Count} departure reminder(s)", sent);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Sending departure reminders failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
