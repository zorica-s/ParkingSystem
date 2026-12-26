using Bank.Api.Data;
using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly BankDbContext db;

    public AuditLogRepository(BankDbContext db)
    {
        this.db = db;
    }

    public async Task AddAsync(AuditLog log)
    {
        db.AuditLogs.Add(log);
        await db.SaveChangesAsync();
    }
}
