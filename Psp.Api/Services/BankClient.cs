using System.Net;
using Psp.Api.Dtos;
using Psp.Api.Entities;

namespace Psp.Api.Services;

// Calls the bank over HTTPS. The API key is in user secrets (see scripts/setup-secrets.ps1).
public class BankClient : IBankClient
{
    private readonly HttpClient httpClient;
    private readonly IConfiguration config;
    private readonly ILogger<BankClient> logger;

    public BankClient(HttpClient httpClient, IConfiguration config, ILogger<BankClient> logger)
    {
        this.httpClient = httpClient;
        this.config = config;
        this.logger = logger;
    }

    private class CreatePaymentResponse
    {
        public Guid PaymentId { get; set; }
        public string PaymentUrl { get; set; } = "";
    }

    // This sends requests to the bank (Table 2 of the specification) and returns the payment URL for the PSP to redirect the user to.
    public async Task<(Guid PaymentId, string PaymentUrl)?> CreatePaymentAsync(
        PaymentTransaction transaction, string bankMerchantId, string type)
    {
        // Data from Table 2 of the specification.
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments")
        {
            Content = JsonContent.Create(new
            {
                merchantId = bankMerchantId,
                amount = transaction.Amount,
                currency = transaction.Currency,
                stan = transaction.Stan,
                pspTimestamp = transaction.PspTimestamp,
                type
            })
        };
        request.Headers.Add("X-Api-Key", config["Bank:ApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Bank refused transaction {Id}: {Status}", transaction.Id, response.StatusCode);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<CreatePaymentResponse>();
            return result == null ? null : (result.PaymentId, result.PaymentUrl);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Bank is not reachable");
            return null;
        }
    }

    public async Task<BankResultRequest?> GetStatusAsync(Guid paymentId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/payments/{paymentId}/status");
        request.Headers.Add("X-Api-Key", config["Bank:ApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new BankResultRequest { PaymentId = paymentId, Status = "NOT_FOUND" };
            }
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Bank refused status check of payment {PaymentId}: {Status}", paymentId, response.StatusCode);
                return null;
            }
            return await response.Content.ReadFromJsonAsync<BankResultRequest>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Runs every few seconds, so only a short message (no stack trace). The job tries again next time.
            logger.LogWarning("Bank is not reachable, status check of payment {PaymentId} will be retried: {Error}",
                paymentId, ex.Message);
            return null;
        }
    }

    public async Task<bool> RefundAsync(Guid paymentId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/payments/{paymentId}/refund");
        request.Headers.Add("X-Api-Key", config["Bank:ApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Bank refused refund of payment {PaymentId}: {Status}", paymentId, response.StatusCode);
            }
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning("Bank is not reachable, payment {PaymentId} is not refunded: {Error}", paymentId, ex.Message);
            return false;
        }
    }
}
