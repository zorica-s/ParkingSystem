namespace Psp.Api.Services;

public class CheckoutView
{
    public Guid TransactionId { get; set; }
    public string ClientName { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public string Status { get; set; } = "";
    public List<(string Code, string Name)> PaymentMethods { get; set; } = new();
}

public interface ICheckoutService
{
    // Returns null if the transaction doesn't exist.
    Task<CheckoutView?> GetAsync(Guid transactionId);

    // The user chose a payment method. Returns the page to redirect to (bank payment page,
    // or the client's ERROR_URL on a technical error), or a message to show on the checkout page.
    Task<(string? RedirectUrl, string? Message)> ChooseMethodAsync(Guid transactionId, string methodCode);
}
