using Bank.Api.Entities;

namespace Bank.Api.Services;

// Calls the PSP over HTTPS. The API key is in user secrets (see scripts/setup-secrets.ps1).
public class PspNotifier : IPspNotifier
{
    private readonly HttpClient httpClient;
    private readonly IConfiguration config;
    private readonly ILogger<PspNotifier> logger;

    public PspNotifier(HttpClient httpClient, IConfiguration config, ILogger<PspNotifier> logger)
    {
        this.httpClient = httpClient;
        this.config = config;
        this.logger = logger;
    }

    public async Task SendResultAsync(PaymentRequest payment)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/bank/callback")
        {
            Content = JsonContent.Create(new
            {
                paymentId = payment.PaymentId,
                stan = payment.Stan,
                status = payment.Status.ToString(),
                globalTransactionId = payment.GlobalTransactionId,
                acquirerTimestamp = payment.AcquirerTimestamp
            })
        };
        request.Headers.Add("X-Api-Key", config["Psp:CallbackApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("PSP refused result of payment {PaymentId}: {Status}", payment.PaymentId, response.StatusCode);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // No connection or no answer in time (timeout). The payment stays saved in the bank
            // and the PSP asks for its status later (StatusCheckJob).
            logger.LogWarning(ex, "PSP is not reachable, result of payment {PaymentId} not sent", payment.PaymentId);
        }
    }
}
