using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IVehicleRepository
{
    Task<List<Vehicle>> GetByUserAsync(Guid userId);
    Task<Vehicle?> GetByIdAsync(Guid id);
    Task<bool> ExistsAsync(Guid userId, string plateNumber);
    Task<bool> HasParkingHistoryAsync(Guid vehicleId);
    Task AddAsync(Vehicle vehicle);
    Task DeleteAsync(Vehicle vehicle);
}
