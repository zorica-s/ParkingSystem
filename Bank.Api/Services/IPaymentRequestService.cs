using Bank.Api.Dtos;

namespace Bank.Api.Services;

public interface IPaymentRequestService
{
    // Returns null if the merchant id or the API key is wrong,
    // or (QR payment) the amount can't be converted to RSD.
    Task<CreatePaymentResponse?> CreateAsync(string apiKey, CreatePaymentRequest request);

    // Status check by the PSP. Returns null if the payment doesn't exist or the API key is wrong.
    Task<PaymentStatusResponse?> GetStatusAsync(string apiKey, Guid paymentId);
}
