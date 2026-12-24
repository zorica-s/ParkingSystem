using Psp.Api.Entities;

namespace Psp.Api.Plugins;

// One payment method (card, QR, ...). A new method = a new class that implements this interface,
// registered in Program.cs, and a row in the PaymentMethods table with the same Code.
public interface IPaymentPlugin
{
    // Must be the same as PaymentMethod.Code in the database (CARD, QR, ...).
    string Code { get; }

    // Starts the payment for a transaction that already has STAN and PSP_TIMESTAMP.
    // Returns PAYMENT_ID and PAYMENT_URL (the page the user goes to), or null on a technical error.
    Task<(Guid PaymentId, string PaymentUrl)?> StartAsync(PaymentTransaction transaction);

    // Returns the money of a successful payment. False if it was not confirmed (the client tries again later).
    Task<bool> RefundAsync(PaymentTransaction transaction);
}
