namespace Bank.Api.Entities;

// A seller that receives payments through the PSP (e.g. the parking system).
public class Merchant
{
    public Guid Id { get; set; }

    // MERCHANT_ID that the PSP sends to the bank.
    public string BankMerchantId { get; set; } = "";
    public string Name { get; set; } = "";

    // Hash of the PSP's API key, used to check requests from the PSP.
    public string ApiKeyHash { get; set; } = "";

    // Account that receives the money.
    public Guid AccountId { get; set; }

    public Account? Account { get; set; }
}
