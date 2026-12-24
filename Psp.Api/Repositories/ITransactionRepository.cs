using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public interface ITransactionRepository
{
    // Also loads the payment method.
    Task<PaymentTransaction?> GetByOrderAsync(Guid clientId, Guid merchantOrderId);

    // Also loads the client and the client's payment methods.
    Task<PaymentTransaction?> GetByIdAsync(Guid id);

    // Finds the transaction by the bank's PAYMENT_ID. Also loads the client.
    Task<PaymentTransaction?> GetByPaymentIdAsync(Guid paymentId);

    // PENDING transactions that already have a bank payment (for the status check). Also loads the client.
    Task<List<PaymentTransaction>> GetPendingWithPaymentAsync(int max);

    // Transactions that can't be paid any more and the bank can't be asked about them. Also loads the client.
    // - CREATED before createdBefore: the user didn't choose a payment method;
    // - PENDING since before pendingBefore without a bank payment: the bank didn't return the payment link.
    Task<List<PaymentTransaction>> GetAbandonedAsync(DateTime createdBefore, DateTime pendingBefore, int max);

    // Returns false if a transaction for the same order was saved at the same moment (unique index).
    Task<bool> TryAddAsync(PaymentTransaction transaction);

    Task SaveAsync();

    // Returns false (and saves nothing) if another request changed the transaction's status in the meantime.
    Task<bool> TrySaveAsync();
}
