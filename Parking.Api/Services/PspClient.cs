using System.Net;
using Parking.Api.Dtos;
using Parking.Api.Entities;

namespace Parking.Api.Services;

// Calls the PSP over HTTPS. The base address and the API key come from configuration
// (the API key is in user secrets, see scripts/setup-secrets.ps1).
public class PspClient : IPspClient
{
    private readonly HttpClient httpClient;
    private readonly IConfiguration config;
    private readonly ILogger<PspClient> logger;

    public PspClient(HttpClient httpClient, IConfiguration config, ILogger<PspClient> logger)
    {
        this.httpClient = httpClient;
        this.config = config;
        this.logger = logger;
    }

    private class CreateTransactionResponse
    {
        public string CheckoutUrl { get; set; } = "";
    }

    public async Task<string?> CreateTransactionAsync(ParkingOrder order)
    {
        // Data from Table 1 of the specification. SUCCESS/FAILED/ERROR URLs are saved in the PSP once.
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/transactions")
        {
            Content = JsonContent.Create(new
            {
                merchantId = config["Psp:MerchantId"],
                amount = order.Amount,
                currency = order.Currency,
                merchantOrderId = order.MerchantOrderId,
                merchantTimestamp = order.CreatedAt
            })
        };
        request.Headers.Add("X-Api-Key", config["Psp:ApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("PSP refused order {OrderId}: {Status}", order.Id, response.StatusCode);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<CreateTransactionResponse>();
            return result?.CheckoutUrl;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "PSP is not reachable");
            return null;
        }
    }

    public async Task<PaymentStatusRequest?> GetStatusAsync(Guid merchantOrderId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get,
            $"/api/transactions/{merchantOrderId}/status?merchantId={config["Psp:MerchantId"]}");
        request.Headers.Add("X-Api-Key", config["Psp:ApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new PaymentStatusRequest { MerchantOrderId = merchantOrderId, Status = "NOT_FOUND" };
            }
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("PSP refused status check of order {MerchantOrderId}: {Status}", merchantOrderId, response.StatusCode);
                return null;
            }
            return await response.Content.ReadFromJsonAsync<PaymentStatusRequest>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Runs every minute, so only a short message (no stack trace). The job tries again next time.
            logger.LogWarning("PSP is not reachable, status check of order {MerchantOrderId} will be retried: {Error}",
                merchantOrderId, ex.Message);
            return null;
        }
    }

    public async Task<bool> RefundAsync(Guid merchantOrderId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post,
            $"/api/transactions/{merchantOrderId}/refund?merchantId={config["Psp:MerchantId"]}");
        request.Headers.Add("X-Api-Key", config["Psp:ApiKey"]);

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("PSP didn't confirm refund of order {MerchantOrderId}: {Status}", merchantOrderId, response.StatusCode);
            }
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning("PSP is not reachable, refund of order {MerchantOrderId} will be retried: {Error}",
                merchantOrderId, ex.Message);
            return false;
        }
    }
}
