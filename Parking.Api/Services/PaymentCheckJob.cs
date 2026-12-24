namespace Parking.Api.Services;

// Background job: every minute asks the PSP for the status of orders that stay PENDING.
// Needed when the PSP's message didn't arrive (e.g. Parking was down), so a paid parking is still activated.
// It also sends the refunds of paid orders whose parking couldn't be started or extended.
public class PaymentCheckJob : BackgroundService
{
    private readonly IServiceScopeFactory scopeFactory;
    private readonly IConfiguration config;
    private readonly ILogger<PaymentCheckJob> logger;

    public PaymentCheckJob(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<PaymentCheckJob> logger)
    {
        this.scopeFactory = scopeFactory;
        this.config = config;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("PaymentCheck:IntervalSeconds", 60));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Services and the DbContext are scoped, so a new scope is made for every run.
                using var scope = scopeFactory.CreateScope();
                var paymentStatusService = scope.ServiceProvider.GetRequiredService<IPaymentStatusService>();
                await paymentStatusService.CheckPendingAsync();
                await paymentStatusService.SendRefundsAsync();
            }
            catch (Exception ex)
            {
                // The job must keep running, it will try again next time.
                logger.LogError(ex, "Payment status check failed");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
