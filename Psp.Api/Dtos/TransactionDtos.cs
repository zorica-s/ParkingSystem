using System.ComponentModel.DataAnnotations;

namespace Psp.Api.Dtos;

// Data that the client sends (Table 1 of the specification).
// The API key is sent in the X-Api-Key header. SUCCESS_URL, FAILED_URL and ERROR_URL
// are saved once per client, so they are not sent with every request.
public class CreateTransactionRequest
{
    [Required] public string MerchantId { get; set; } = "";
    [Required] public decimal Amount { get; set; }
    [Required] public string Currency { get; set; } = "";
    [Required] public Guid MerchantOrderId { get; set; }
    [Required] public DateTime MerchantTimestamp { get; set; }
}

// Same data as the status message that the PSP sends to the client.
public class TransactionStatusResponse
{
    public Guid MerchantOrderId { get; set; }
    public string Status { get; set; } = "";
    public string? GlobalTransactionId { get; set; }
    public DateTime? AcquirerTimestamp { get; set; }
}

public class CreateTransactionResponse
{
    public Guid TransactionId { get; set; }
    public string CheckoutUrl { get; set; } = "";
}
