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

    // Where the user goes back after paying on the bank page: SUCCESS_URL, FAILED_URL or ERROR_URL.
    Task<string?> GetReturnUrlAsync(Guid paymentId);
}
