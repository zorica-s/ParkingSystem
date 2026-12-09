using Microsoft.EntityFrameworkCore;
using Parking.Api.Data;
using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ParkingDbContext db;

    public OrderRepository(ParkingDbContext db)
    {
        this.db = db;
    }

    public Task<ParkingOrder?> GetByIdAsync(Guid id)
    {
        return db.Orders
            .Include(o => o.Zone)
            .Include(o => o.Vehicle)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task AddAsync(ParkingOrder order)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return db.SaveChangesAsync();
    }
}
