using Parking.Api.Dtos;

namespace Parking.Api.Services;

public enum DeleteVehicleResult
{
    Deleted,
    NotFound,
    HasParkingHistory
}

public interface IVehicleService
{
    Task<List<VehicleResponse>> GetMyVehiclesAsync(Guid userId);

    // Returns null if the user already has a vehicle with this plate.
    Task<VehicleResponse?> AddAsync(Guid userId, AddVehicleRequest request);

    Task<DeleteVehicleResult> DeleteAsync(Guid userId, Guid vehicleId);
}
