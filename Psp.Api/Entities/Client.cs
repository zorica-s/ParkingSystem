namespace Psp.Api.Entities;

// A shop or system that uses the PSP for payments. The parking system is one client.
public class Client
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";

    // MERCHANT_ID that the client sends with every request.
    public string MerchantId { get; set; } = "";

    // Hash of the client's API key, used to check requests from the client.
    public string ApiKeyHash { get; set; } = "";

    // Key that the PSP sends when it calls the client's StatusUrl.
    public byte[] CallbackKeyEncrypted { get; set; } = [];

    public string SuccessUrl { get; set; } = "";
    public string FailedUrl { get; set; } = "";
    public string ErrorUrl { get; set; } = "";
    public string StatusUrl { get; set; } = "";

    // MERCHANT_ID of this client in the bank.
    public string BankMerchantId { get; set; } = "";

    public List<ClientPaymentMethod> PaymentMethods { get; set; } = new();
}
