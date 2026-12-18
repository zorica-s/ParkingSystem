namespace Bank.Api.Entities;

// One payment link (PAYMENT_URL). Valid 10 minutes, only one attempt.
public class PaymentRequest
{
    public Guid PaymentId { get; set; }
    public Guid MerchantId { get; set; }

    // Sent by the PSP, used together with MerchantId to find the payment.
    public string Stan { get; set; } = "";
    public DateTime PspTimestamp { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public PaymentType Type { get; set; }

    // QR payment only: IPS works only in RSD, so the amount is converted with the exchange rate
    // when the payment is created (ExchangeRate = 1 for RSD).
    public decimal? AmountRsd { get; set; }
    public decimal? ExchangeRate { get; set; }

    // QR payment only: payment reference in the QR code (RO field), used by the mobile app to find the payment.
    public string? QrReference { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Used { get; set; }
    public PaymentStatus Status { get; set; }

    // Set when the payment is made.
    public Guid? PayerAccountId { get; set; }
    public string? GlobalTransactionId { get; set; }
    public DateTime? AcquirerTimestamp { get; set; }

    public Merchant? Merchant { get; set; }
    public Account? PayerAccount { get; set; }
}
