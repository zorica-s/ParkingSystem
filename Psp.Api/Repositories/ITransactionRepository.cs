using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public interface ITransactionRepository
{
    Task<PaymentTransaction?> GetByOrderAsync(Guid clientId, Guid merchantOrderId);

    // Also loads the client and the client's payment methods.
    Task<PaymentTransaction?> GetByIdAsync(Guid id);

    // Finds the transaction by the bank's PAYMENT_ID. Also loads the client.
    Task<PaymentTransaction?> GetByPaymentIdAsync(Guid paymentId);

    Task AddAsync(PaymentTransaction transaction);
    Task SaveAsync();
}
