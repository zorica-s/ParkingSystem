using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IOrderRepository
{
    // Also loads the zone, vehicle, session and user of the order.
    Task<ParkingOrder?> GetByIdAsync(Guid id);

    // Finds the order by the id that was sent to the PSP (MERCHANT_ORDER_ID).
    Task<ParkingOrder?> GetByMerchantOrderIdAsync(Guid merchantOrderId);

    Task AddAsync(ParkingOrder order);

    // Saves changes made to orders that were loaded from this repository.
    Task SaveAsync();
}
