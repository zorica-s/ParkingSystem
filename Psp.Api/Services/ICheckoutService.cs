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
}
