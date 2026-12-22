using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public interface ITransactionRepository
{
    Task<PaymentTransaction?> GetByOrderAsync(Guid clientId, Guid merchantOrderId);

    // Also loads the client and the client's payment methods.
    Task<PaymentTransaction?> GetByIdAsync(Guid id);

    // Finds the transaction by the bank's PAYMENT_ID. Also loads the client.
    Task<PaymentTransaction?> GetByPaymentIdAsync(Guid paymentId);

    // PENDING transactions that already have a bank payment (for the status check). Also loads the client.
    Task<List<PaymentTransaction>> GetPendingWithPaymentAsync(int max);

    // Returns false if a transaction for the same order was saved at the same moment (unique index).
    Task<bool> TryAddAsync(PaymentTransaction transaction);

    Task SaveAsync();

    // Returns false (and saves nothing) if another request changed the transaction's status in the meantime.
    Task<bool> TrySaveAsync();
}
