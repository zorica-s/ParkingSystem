using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public interface IPaymentRequestRepository
{
    // Also loads the merchant and its account.
    Task<PaymentRequest?> GetByIdAsync(Guid paymentId);

    // QR payment: finds the payment by the reference from the QR code. Also loads the merchant and its account.
    Task<PaymentRequest?> GetByQrReferenceAsync(string reference);

    Task<PaymentRequest?> GetByStanAsync(Guid merchantId, string stan, DateTime pspTimestamp);

    Task AddAsync(PaymentRequest request);

    // A payment that was not paid within 10 minutes becomes EXPIRED. The payment is also refreshed from the database.
    // A payment that was started but never got a result (the bank stopped in the middle) becomes FAILED.
    // One update with a condition, so it can't overwrite a payment that is being paid at that moment.
    Task ExpireIfNeededAsync(PaymentRequest payment);

    // Marks the payment link as used. Returns false if it was already used
    // (one update in the database, so two clicks at the same time can't both pass).
    Task<bool> TryMarkUsedAsync(Guid paymentId);

    // Reserves the money on the payer's account and marks the payment as SUCCESS, both in one
    // database transaction. Returns false (and changes nothing) if there is not enough money.
    Task<bool> ReserveAndMarkPaidAsync(PaymentRequest payment, Guid payerAccountId);

    // Releases the reserved money and marks the payment as REFUNDED, both in one database transaction.
    // Returns false (and changes nothing) if the payment is not SUCCESS, so it can't be refunded twice.
    Task<bool> TryRefundAsync(PaymentRequest payment);

    Task SaveAsync();
}
