using System.ComponentModel.DataAnnotations;

namespace Bank.Api.Dtos;

// Data that the PSP sends. The API key is in the X-Api-Key header.
public class CreatePaymentRequest
{
    [Required] public string MerchantId { get; set; } = "";
    [Required] public decimal Amount { get; set; }
    [Required] public string Currency { get; set; } = "";
    [Required] public string Stan { get; set; } = "";
    [Required] public DateTime PspTimestamp { get; set; }
    [Required] public string Type { get; set; } = "CARD";
}

// Status of a payment, for the PSP's status check (same data as the result the bank sends to the PSP).
public class PaymentStatusResponse
{
    public Guid PaymentId { get; set; }
    public string Stan { get; set; } = "";
    public string Status { get; set; } = "";
    public string? GlobalTransactionId { get; set; }
    public DateTime? AcquirerTimestamp { get; set; }
}

public class CreatePaymentResponse
{
    public Guid PaymentId { get; set; }
    public string PaymentUrl { get; set; } = "";
}
