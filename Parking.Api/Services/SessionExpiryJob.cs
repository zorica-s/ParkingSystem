namespace Parking.Api.Services;

// Background job (system design 1.5): every 30 seconds it sets ended sessions to EXPIRED
// and sends the expiry notifications that are due.
public class SessionExpiryJob : BackgroundService
{
    private readonly IServiceScopeFactory scopeFactory;
    private readonly IConfiguration config;
    private readonly ILogger<SessionExpiryJob> logger;

    public SessionExpiryJob(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<SessionExpiryJob> logger)
    {
        this.scopeFactory = scopeFactory;
        this.config = config;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("Notifications:IntervalSeconds", 30));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Services and the DbContext are scoped, so a new scope is made for every run.
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IExpiryNotificationService>().CheckSessionsAsync();
            }
            catch (Exception ex)
            {
                // The job must keep running, it will try again next time.
                logger.LogError(ex, "Session expiry check failed");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
