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
}
