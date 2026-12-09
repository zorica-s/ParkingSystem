using Psp.Api.Data;
using Psp.Api.Entities;

namespace Psp.Api.Repositories;

// Records important events (e.g. payment status changes). Never write card data here.
public class AuditLogRepository : IAuditLogRepository
{
    private readonly PspDbContext db;

    public AuditLogRepository(PspDbContext db)
    {
        this.db = db;
    }

    public async Task AddAsync(string action, string details)
    {
        db.AuditLogs.Add(new AuditLog { Action = action, Details = details, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }
}
