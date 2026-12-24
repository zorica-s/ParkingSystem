using Bank.Api.Data;
using Bank.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Repositories;

public class PaymentRequestRepository : IPaymentRequestRepository
{
    // A payment that was started is finished in a few seconds. If it still has no result
    // this long after the link expired, the bank was stopped in the middle of it.
    private static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(5);

    private readonly BankDbContext db;

    public PaymentRequestRepository(BankDbContext db)
    {
        this.db = db;
    }

    public Task<PaymentRequest?> GetByIdAsync(Guid paymentId)
    {
        return db.PaymentRequests
            .Include(p => p.Merchant).ThenInclude(m => m!.Account)
            .FirstOrDefaultAsync(p => p.PaymentId == paymentId);
    }

    public Task<PaymentRequest?> GetByQrReferenceAsync(string reference)
    {
        return db.PaymentRequests
            .Include(p => p.Merchant).ThenInclude(m => m!.Account)
            .FirstOrDefaultAsync(p => p.QrReference == reference);
    }

    public Task<PaymentRequest?> GetByStanAsync(Guid merchantId, string stan, DateTime pspTimestamp)
    {
        return db.PaymentRequests.FirstOrDefaultAsync(p =>
            p.MerchantId == merchantId && p.Stan == stan && p.PspTimestamp == pspTimestamp);
    }

    public async Task AddAsync(PaymentRequest request)
    {
        db.PaymentRequests.Add(request);
        await db.SaveChangesAsync();
    }

    public async Task ExpireIfNeededAsync(PaymentRequest payment)
    {
        var now = DateTime.UtcNow;
        if (payment.Status != PaymentStatus.CREATED || payment.ExpiresAt >= now)
        {
            return;
        }

        if (!payment.Used)
        {
            // Nobody tried to pay in time.
            await db.PaymentRequests
                .Where(p => p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.CREATED && !p.Used)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.EXPIRED));
        }
        else if (payment.ExpiresAt < now - StuckAfter)
        {
            // The link was used, but the bank stopped before the result was saved. No money was taken,
            // because the reservation and SUCCESS are saved together (ReserveAndMarkPaidAsync).
            await db.PaymentRequests
                .Where(p => p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.CREATED && p.Used)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.FAILED));
        }

        await db.Entry(payment).ReloadAsync();
    }

    public async Task<bool> TryMarkUsedAsync(Guid paymentId)
    {
        var updated = await db.PaymentRequests
            .Where(p => p.PaymentId == paymentId && !p.Used && p.Status == PaymentStatus.CREATED)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Used, true));
        return updated == 1;
    }

    public async Task<bool> ReserveAndMarkPaidAsync(PaymentRequest payment, Guid payerAccountId)
    {
        using var transaction = await db.Database.BeginTransactionAsync();

        // One UPDATE that checks and reserves at the same time:
        //   UPDATE Accounts SET Reserved = Reserved + @amount WHERE Id = @id AND Balance - Reserved >= @amount
        // Two payments from the same account at the same time can't both pass (special case 8).
        var amount = GetReservedAmount(payment);
        var reserved = await db.Accounts
            .Where(a => a.Id == payerAccountId && a.Balance - a.Reserved >= amount)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Reserved, a => a.Reserved + amount));

        if (reserved == 0)
        {
            return false;
        }

        payment.Status = PaymentStatus.SUCCESS;
        payment.PayerAccountId = payerAccountId;
        payment.GlobalTransactionId = Guid.NewGuid().ToString("N").ToUpper();
        payment.AcquirerTimestamp = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> TryRefundAsync(PaymentRequest payment)
    {
        using var transaction = await db.Database.BeginTransactionAsync();

        // Two refund requests at the same time can't both pass: only one of them finds the status SUCCESS.
        var updated = await db.PaymentRequests
            .Where(p => p.PaymentId == payment.PaymentId && p.Status == PaymentStatus.SUCCESS)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatus.REFUNDED));

        if (updated == 1)
        {
            var amount = GetReservedAmount(payment);
            await db.Accounts
                .Where(a => a.Id == payment.PayerAccountId)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Reserved, a => a.Reserved - amount));
            await transaction.CommitAsync();
        }

        await db.Entry(payment).ReloadAsync();
        return updated == 1;
    }

    // QR payment is always in RSD (converted amount).
    private static decimal GetReservedAmount(PaymentRequest payment)
    {
        return payment.Type == PaymentType.QR ? payment.AmountRsd!.Value : payment.Amount;
    }

    public Task SaveAsync()
    {
        return db.SaveChangesAsync();
    }
}
