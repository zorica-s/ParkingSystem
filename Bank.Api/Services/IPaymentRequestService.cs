using Bank.Api.Dtos;

namespace Bank.Api.Services;

public interface IPaymentRequestService
{
    // Returns null if the merchant id or the API key is wrong.
    Task<CreatePaymentResponse?> CreateAsync(string apiKey, CreatePaymentRequest request);
}
