using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public interface IPaymentRequestRepository
{
    // Also loads the merchant.
    Task<PaymentRequest?> GetByIdAsync(Guid paymentId);

    Task<PaymentRequest?> GetByStanAsync(Guid merchantId, string stan, DateTime pspTimestamp);

    Task AddAsync(PaymentRequest request);

    // Marks the payment link as used. Returns false if it was already used
    // (one update in the database, so two clicks at the same time can't both pass).
    Task<bool> TryMarkUsedAsync(Guid paymentId);

    // Reserves the money on the payer's account and marks the payment as SUCCESS, both in one
    // database transaction. Returns false (and changes nothing) if there is not enough money.
    Task<bool> ReserveAndMarkPaidAsync(PaymentRequest payment, Guid payerAccountId);

    Task SaveAsync();
}
