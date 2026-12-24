using Microsoft.Data.SqlClient;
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

    public Task<List<ParkingOrder>> GetPendingAsync(DateTime startedBefore, int max)
    {
        return db.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.PENDING
                && (o.PaymentStartedAt == null || o.PaymentStartedAt < startedBefore))
            .OrderBy(o => o.PaymentStartedAt)
            .Take(max)
            .ToListAsync();
    }

    public Task<List<ParkingOrder>> GetToRefundAsync(int max)
    {
        return db.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.REFUND_PENDING)
            .OrderBy(o => o.PaidAt)
            .Take(max)
            .ToListAsync();
    }

    public Task MarkRefundedAsync(Guid orderId)
    {
        return db.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.REFUND_PENDING)
            .ExecuteUpdateAsync(u => u.SetProperty(o => o.Status, OrderStatus.REFUNDED));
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

    public async Task<bool> TrySaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (IsConflict(ex))
        {
            // Forget everything that was loaded, so the caller gets fresh data from the database.
            db.ChangeTracker.Clear();
            return false;
        }
    }

    // The status was changed by another request, or a unique index refused the row (2601, 2627),
    // e.g. a second active session of the same vehicle.
    private static bool IsConflict(DbUpdateException ex)
    {
        return ex is DbUpdateConcurrencyException
            || ex.InnerException is SqlException { Number: 2601 or 2627 };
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
