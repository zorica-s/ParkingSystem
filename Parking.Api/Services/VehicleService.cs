using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class VehicleService : IVehicleService
{
    private readonly IVehicleRepository vehicleRepository;

    public VehicleService(IVehicleRepository vehicleRepository)
    {
        this.vehicleRepository = vehicleRepository;
    }

    public async Task<List<VehicleResponse>> GetMyVehiclesAsync(Guid userId)
    {
        var vehicles = await vehicleRepository.GetByUserAsync(userId);
        return [.. vehicles.Select(ToResponse)];
    }

    public async Task<VehicleResponse?> AddAsync(Guid userId, AddVehicleRequest request)
    {
        var plate = request.PlateNumber.Trim().ToUpper();

        if (await vehicleRepository.ExistsAsync(userId, plate))
        {
            return null;
        }

        var vehicle = new Vehicle
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PlateNumber = plate
        };

        await vehicleRepository.AddAsync(vehicle);
        return ToResponse(vehicle);
    }

    public async Task<DeleteVehicleResult> DeleteAsync(Guid userId, Guid vehicleId)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(vehicleId);

        // Users can only delete their own vehicles.
        if (vehicle == null || vehicle.UserId != userId)
        {
            return DeleteVehicleResult.NotFound;
        }

        if (await vehicleRepository.HasParkingHistoryAsync(vehicleId))
        {
            return DeleteVehicleResult.HasParkingHistory;
        }

        await vehicleRepository.DeleteAsync(vehicle);
        return DeleteVehicleResult.Deleted;
    }

    private static VehicleResponse ToResponse(Vehicle vehicle)
    {
        return new VehicleResponse
        {
            Id = vehicle.Id,
            PlateNumber = vehicle.PlateNumber
        };
    }
}
