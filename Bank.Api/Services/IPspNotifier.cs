using Bank.Api.Entities;

namespace Bank.Api.Services;

public interface IPspNotifier
{
    // Sends the payment result to the PSP (status, STAN, GLOBAL_TRANSACTION_ID, ACQUIRER_TIMESTAMP).
    Task SendResultAsync(PaymentRequest payment);
}
