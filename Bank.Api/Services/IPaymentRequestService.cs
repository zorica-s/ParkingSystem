using Bank.Api.Dtos;

namespace Bank.Api.Services;

public enum PaymentStatusResult
{
    Found,
    Unauthorized,
    NotFound
}

public enum RefundResult
{
    Refunded,
    Unauthorized,
    NotFound,
    NotPaid
}

public interface IPaymentRequestService
{
    // Returns null if the merchant id or the API key is wrong,
    // or (QR payment) the amount can't be converted to RSD.
    Task<CreatePaymentResponse?> CreateAsync(string apiKey, CreatePaymentRequest request);

    // Status check by the PSP.
    Task<(PaymentStatusResult Result, PaymentStatusResponse? Response)> GetStatusAsync(string apiKey, Guid paymentId);

    // Refund requested by the PSP: the reserved money is released on the account that paid.
    // The same request sent again returns Refunded and changes nothing.
    Task<RefundResult> RefundAsync(string apiKey, Guid paymentId);
}
