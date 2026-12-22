using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Psp.Api.Entities;

namespace Psp.Api.Services;

// Calls the client's StatusUrl over HTTPS. The client's callback key is stored encrypted
// in the database (Client.CallbackKeyEncrypted) and is decrypted only to send it.
public class ClientNotifier : IClientNotifier
{
    private readonly HttpClient httpClient;
    private readonly IDataProtector protector;
    private readonly ILogger<ClientNotifier> logger;

    public ClientNotifier(HttpClient httpClient, IDataProtectionProvider dataProtection, ILogger<ClientNotifier> logger)
    {
        this.httpClient = httpClient;
        this.protector = dataProtection.CreateProtector("ClientCallbackKey");
        this.logger = logger;
    }

    public async Task<bool> SendStatusAsync(PaymentTransaction transaction)
    {
        var client = transaction.Client!;
        var request = new HttpRequestMessage(HttpMethod.Post, client.StatusUrl)
        {
            Content = JsonContent.Create(new
            {
                merchantOrderId = transaction.MerchantOrderId,
                status = transaction.Status.ToString(),
                globalTransactionId = transaction.GlobalTransactionId,
                acquirerTimestamp = transaction.AcquirerTimestamp
            })
        };
        request.Headers.Add("X-Api-Key", Encoding.UTF8.GetString(protector.Unprotect(client.CallbackKeyEncrypted)));

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Client {Client} refused status of transaction {Id}: {Status}",
                    client.MerchantId, transaction.Id, response.StatusCode);
            }
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Client {Client} is not reachable", client.MerchantId);
            return false;
        }
    }
}
