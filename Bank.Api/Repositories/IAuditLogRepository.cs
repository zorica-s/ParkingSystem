using Bank.Api.Entities;

namespace Bank.Api.Repositories;

// Only adding: the log can't be changed or deleted from the application.
public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log);
}
