using Microsoft.EntityFrameworkCore;
using Parking.Api.Data;
using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public class VehicleRepository : IVehicleRepository
{
    private readonly ParkingDbContext _db;

    public VehicleRepository(ParkingDbContext db)
    {
        _db = db;
    }

    public Task<List<Vehicle>> GetByUserAsync(Guid userId)
    {
        return _db.Vehicles
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.PlateNumber)
            .ToListAsync();
    }

    public Task<Vehicle?> GetByIdAsync(Guid id)
    {
        return _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id);
    }

    public Task<bool> ExistsAsync(Guid userId, string plateNumber)
    {
        return _db.Vehicles.AnyAsync(v => v.UserId == userId && v.PlateNumber == plateNumber);
    }

    // A vehicle that was already used for parking can't be deleted, because orders and sessions point to it.
    public async Task<bool> HasParkingHistoryAsync(Guid vehicleId)
    {
        return await _db.Orders.AnyAsync(o => o.VehicleId == vehicleId)
            || await _db.Sessions.AnyAsync(s => s.VehicleId == vehicleId);
    }

    public async Task AddAsync(Vehicle vehicle)
    {
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Vehicle vehicle)
    {
        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync();
    }
}
