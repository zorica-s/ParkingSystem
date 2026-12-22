using Psp.Api.Dtos;

namespace Psp.Api.Services;

public enum BankResultStatus
{
    Handled,
    Unauthorized,
    NotFound
}

public interface IPaymentResultService
{
    // The bank sent the payment result: save it and send the status to the client.
    Task<BankResultStatus> HandleBankResultAsync(string apiKey, BankResultRequest request);

    // Status check: asks the bank for the PENDING transactions and saves the final ones
    // (QR payment, or the bank's message didn't arrive). Called by StatusCheckJob.
    Task CheckPendingAsync();

    // Finishes transactions that nobody will finish: no payment method chosen in 15 minutes (EXPIRED),
    // or the bank didn't return the payment link (FAILED). Called by StatusCheckJob.
    Task CloseAbandonedAsync();

    // Where the user goes back after paying on the bank page: SUCCESS_URL, FAILED_URL or ERROR_URL.
    Task<string?> GetReturnUrlAsync(Guid paymentId);
}
