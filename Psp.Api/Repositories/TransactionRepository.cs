using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly PspDbContext db;

    public TransactionRepository(PspDbContext db)
    {
        this.db = db;
    }

    public Task<PaymentTransaction?> GetByOrderAsync(Guid clientId, Guid merchantOrderId)
    {
        return db.Transactions.Include(t => t.PaymentMethod).FirstOrDefaultAsync(t => t.ClientId == clientId && t.MerchantOrderId == merchantOrderId);
    }

    public Task<PaymentTransaction?> GetByIdAsync(Guid id)
    {
        return db.Transactions
            .Include(t => t.Client!).ThenInclude(c => c.PaymentMethods).ThenInclude(p => p.PaymentMethod)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public Task<PaymentTransaction?> GetByPaymentIdAsync(Guid paymentId)
    {
        return db.Transactions.Include(t => t.Client).FirstOrDefaultAsync(t => t.PaymentId == paymentId);
    }

    public Task<List<PaymentTransaction>> GetPendingWithPaymentAsync(int max)
    {
        return db.Transactions
            .Include(t => t.Client)
            .Where(t => t.Status == TransactionStatus.PENDING && t.PaymentId != null)
            .OrderBy(t => t.PspTimestamp)
            .Take(max)
            .ToListAsync();
    }

    public Task<List<PaymentTransaction>> GetAbandonedAsync(DateTime createdBefore, DateTime pendingBefore, int max)
    {
        return db.Transactions
            .Include(t => t.Client)
            .Where(t => (t.Status == TransactionStatus.CREATED && t.CreatedAt < createdBefore)
                || (t.Status == TransactionStatus.PENDING && t.PaymentId == null && t.PspTimestamp < pendingBefore))
            .OrderBy(t => t.CreatedAt)
            .Take(max)
            .ToListAsync();
    }

    public async Task<bool> TryAddAsync(PaymentTransaction transaction)
    {
        db.Transactions.Add(transaction);
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.Entry(transaction).State = EntityState.Detached;
            return false;
        }
    }

    public Task SaveAsync()
    {
        return db.SaveChangesAsync();
    }

    public async Task<bool> TrySaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Forget the refused changes, so the next SaveChanges doesn't try them again.
            foreach (var entry in ex.Entries)
            {
                entry.State = EntityState.Detached;
            }
            return false;
        }
    }
}
