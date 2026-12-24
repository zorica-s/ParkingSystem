using Parking.Api.Dtos;

namespace Parking.Api.Services;

public enum PaymentStatusResult
{
    Handled,
    OrderNotFound
}

public interface IPaymentStatusService
{
    // Handles the payment status from the PSP: activates the parking session on SUCCESS.
    Task<PaymentStatusResult> HandleAsync(PaymentStatusRequest request);

    // Status check: asks the PSP for the orders that stay PENDING and handles the final statuses
    // (the PSP's message didn't arrive). Called by PaymentCheckJob.
    Task CheckPendingAsync();

    // Asks the PSP to return the money for REFUND_PENDING orders. If it is not confirmed,
    // the order stays REFUND_PENDING and is tried again next time. Called by PaymentCheckJob.
    Task SendRefundsAsync();
}
