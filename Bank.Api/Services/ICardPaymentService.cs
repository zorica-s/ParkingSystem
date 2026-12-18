namespace Bank.Api.Services;

public class PaymentPageView
{
    public Guid PaymentId { get; set; }
    public string MerchantName { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime ExpiresAt { get; set; }

    // QR payment only: amount in RSD, exchange rate and the text of the IPS QR code.
    public decimal? AmountRsd { get; set; }
    public decimal? ExchangeRate { get; set; }
    public string? QrText { get; set; }

    // Null if the form can be shown, otherwise the reason why the link can't be used.
    public string? ClosedMessage { get; set; }
}

public class CardForm
{
    public string? CardNumber { get; set; }
    public string? HolderName { get; set; }
    public string? Expiry { get; set; }
    public string? Cvv { get; set; }
}

public enum CardPaymentOutcome
{
    NotFound,
    LinkClosed,      // expired or already used
    InvalidForm,     // wrong input, the user can correct it (doesn't use the one attempt)
    Success,
    Failed
}

public class CardPaymentResult
{
    public CardPaymentOutcome Outcome { get; set; }
    public PaymentPageView? Page { get; set; }
    public List<string> Errors { get; set; } = new();
    public string Message { get; set; } = "";
}

public interface ICardPaymentService
{
    Task<PaymentPageView?> GetPageAsync(Guid paymentId);
    Task<CardPaymentResult> PayAsync(Guid paymentId, CardForm form);
}
