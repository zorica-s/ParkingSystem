using Psp.Api.Dtos;
using Psp.Api.Entities;

namespace Psp.Api.Services;

public interface IBankClient
{
    // Sends the payment request to the bank (Table 2). Returns PAYMENT_ID and PAYMENT_URL,
    // or null if the bank couldn't be reached or refused the request.
    Task<(Guid PaymentId, string PaymentUrl)?> CreatePaymentAsync(PaymentTransaction transaction, string bankMerchantId, string type);

    // Asks the bank for the status of a payment. NOT_FOUND if the bank doesn't know the payment,
    // null if the bank couldn't be reached.
    Task<BankResultRequest?> GetStatusAsync(Guid paymentId);

    // Asks the bank to refund the payment. False if the bank refused it or couldn't be reached.
    Task<bool> RefundAsync(Guid paymentId);
}
