namespace Psp.Api.Repositories;

public interface IAuditLogRepository
{
    Task AddAsync(string action, string details);
}
