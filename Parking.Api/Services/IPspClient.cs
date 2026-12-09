using Parking.Api.Entities;

namespace Parking.Api.Services;

public interface IPspClient
{
    // Creates a transaction in the PSP and returns the link to the PSP checkout page.
    // Returns null if the PSP couldn't be reached or refused the request.
    Task<string?> CreateTransactionAsync(ParkingOrder order);
}
