using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IOrderRepository
{
    // Also loads the zone, vehicle, session and user of the order.
    Task<ParkingOrder?> GetByIdAsync(Guid id);

    // Finds the order by the id that was sent to the PSP (MERCHANT_ORDER_ID).
    Task<ParkingOrder?> GetByMerchantOrderIdAsync(Guid merchantOrderId);

    // The extension of this session that is not finished yet (CREATED or PENDING), if there is one.
    Task<ParkingOrder?> GetOpenExtensionAsync(Guid sessionId);

    // PENDING orders whose payment was started before the given time (for the status check).
    Task<List<ParkingOrder>> GetPendingAsync(DateTime startedBefore, int max);

    Task<List<ParkingOrder>> GetToRefundAsync(int max);

    Task MarkRefundedAsync(Guid orderId);

    Task AddAsync(ParkingOrder order);

    // Returns false if the database refused the order because of a unique index
    // (e.g. another extension of the same session was saved at the same moment).
    Task<bool> TryAddAsync(ParkingOrder order);

    // Saves all changes (order, session, history) together. Returns false and saves nothing if another
    // request changed the same data in the meantime; the data must then be loaded again.
    Task<bool> TrySaveAsync();
}
