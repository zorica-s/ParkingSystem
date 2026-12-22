namespace Psp.Api.Services;

// Background job: every few seconds asks the bank for the final status of PENDING transactions
// and sends it to the client. Needed for QR payment (paid in the mobile app, not on the bank page)
// and when the bank's message didn't arrive (e.g. the PSP was down).
public class StatusCheckJob : BackgroundService
{
    private readonly IServiceScopeFactory scopeFactory;
    private readonly IConfiguration config;
    private readonly ILogger<StatusCheckJob> logger;

    public StatusCheckJob(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<StatusCheckJob> logger)
    {
        this.scopeFactory = scopeFactory;
        this.config = config;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("StatusCheck:IntervalSeconds", 15));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Services and the DbContext are scoped, so a new scope is made for every run.
                using var scope = scopeFactory.CreateScope();
                var paymentResultService = scope.ServiceProvider.GetRequiredService<IPaymentResultService>();
                await paymentResultService.CheckPendingAsync();
                await paymentResultService.CloseAbandonedAsync();
            }
            catch (Exception ex)
            {
                // The job must keep running, it will try again next time.
                logger.LogError(ex, "Status check failed");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
