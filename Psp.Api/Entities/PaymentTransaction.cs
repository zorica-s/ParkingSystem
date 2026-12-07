namespace Psp.Api.Entities;

public class PaymentTransaction
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }

    // Data from the client.
    public Guid MerchantOrderId { get; set; }
    public DateTime MerchantTimestamp { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";

    // Set when the user chooses the payment method.
    public Guid? PaymentMethodId { get; set; }

    public TransactionStatus Status { get; set; }

    // Set when the request is sent to the bank.
    public string? Stan { get; set; }
    public DateTime? PspTimestamp { get; set; }

    // Returned by the bank.
    public Guid? PaymentId { get; set; }
    public string? PaymentUrl { get; set; }
    public string? GlobalTransactionId { get; set; }
    public DateTime? AcquirerTimestamp { get; set; }

    public DateTime CreatedAt { get; set; }

    public Client? Client { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
}
