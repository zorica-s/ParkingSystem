using Psp.Api.Entities;

namespace Psp.Api.Services;

public interface IBankClient
{
    // Sends the payment request to the bank (Table 2). Returns PAYMENT_ID and PAYMENT_URL,
    // or null if the bank couldn't be reached or refused the request.
    Task<(Guid PaymentId, string PaymentUrl)?> CreatePaymentAsync(PaymentTransaction transaction, string bankMerchantId, string type);
}
