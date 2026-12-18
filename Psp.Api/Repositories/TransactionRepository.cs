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
        return db.Transactions.FirstOrDefaultAsync(t => t.ClientId == clientId && t.MerchantOrderId == merchantOrderId);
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

    public async Task AddAsync(PaymentTransaction transaction)
    {
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return db.SaveChangesAsync();
    }
}
