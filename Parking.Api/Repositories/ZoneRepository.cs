using Microsoft.EntityFrameworkCore;
using Parking.Api.Data;
using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public class ZoneRepository : IZoneRepository
{
    private readonly ParkingDbContext db;

    public ZoneRepository(ParkingDbContext db)
    {
        this.db = db;
    }

    public Task<List<Zone>> GetAllAsync()
    {
        return db.Zones.OrderBy(z => z.Name).ToListAsync();
    }

    public Task<Zone?> GetByIdAsync(Guid id)
    {
        return db.Zones.FirstOrDefaultAsync(z => z.Id == id);
    }
}
