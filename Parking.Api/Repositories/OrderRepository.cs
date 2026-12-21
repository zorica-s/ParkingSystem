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
        return WithDetails().FirstOrDefaultAsync(o => o.Id == id);
    }

    public Task<ParkingOrder?> GetByMerchantOrderIdAsync(Guid merchantOrderId)
    {
        return WithDetails().FirstOrDefaultAsync(o => o.MerchantOrderId == merchantOrderId);
    }

    public Task<ParkingOrder?> GetOpenExtensionAsync(Guid sessionId)
    {
        return db.Orders.FirstOrDefaultAsync(o =>
            o.SessionId == sessionId
            && o.Type == OrderType.EXTENSION
            && (o.Status == OrderStatus.CREATED || o.Status == OrderStatus.PENDING));
    }

    public async Task AddAsync(ParkingOrder order)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }

    public async Task<bool> TryAddAsync(ParkingOrder order)
    {
        db.Orders.Add(order);
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // The order is not kept in the context, so the next SaveChanges doesn't try it again.
            db.Entry(order).State = EntityState.Detached;
            return false;
        }
    }

    public Task SaveAsync()
    {
        return db.SaveChangesAsync();
    }

    private IQueryable<ParkingOrder> WithDetails()
    {
        return db.Orders
            .Include(o => o.Zone)
            .Include(o => o.Vehicle)
            .Include(o => o.Session)
            .Include(o => o.User);
    }
}
