using Parking.Api.Dtos;
using Parking.Api.Entities;

namespace Parking.Api.Services;

public interface IPspClient
{
    // Creates a transaction in the PSP and returns the link to the PSP checkout page.
    // Returns null if the PSP couldn't be reached or refused the request.
    Task<string?> CreateTransactionAsync(ParkingOrder order);

    // Asks the PSP for the payment status of the order. NOT_FOUND if the PSP doesn't know the order,
    // null if the PSP couldn't be reached.
    Task<PaymentStatusRequest?> GetStatusAsync(Guid merchantOrderId);

    // Asks the PSP to refund the order. False if it was not confirmed.
    Task<bool> RefundAsync(Guid merchantOrderId);
}
