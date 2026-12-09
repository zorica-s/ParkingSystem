using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IOrderRepository
{
    // Also loads the zone and the vehicle of the order.
    Task<ParkingOrder?> GetByIdAsync(Guid id);
    Task AddAsync(ParkingOrder order);

    // Saves changes made to orders that were loaded with GetByIdAsync.
    Task SaveAsync();
}
