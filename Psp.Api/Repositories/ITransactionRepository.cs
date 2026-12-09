using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public interface ITransactionRepository
{
    Task<PaymentTransaction?> GetByOrderAsync(Guid clientId, Guid merchantOrderId);

    // Also loads the client and the client's payment methods.
    Task<PaymentTransaction?> GetByIdAsync(Guid id);

    Task AddAsync(PaymentTransaction transaction);
    Task SaveAsync();
}
