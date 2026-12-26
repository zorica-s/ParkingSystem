using Bank.Api.Entities;
using Bank.Api.Repositories;

namespace Bank.Api.Services;

// Writes security events to the AuditLogs table, with the time and the IP address of the request.
public class AuditService : IAuditService
{
    private readonly IAuditLogRepository auditLogRepository;
    private readonly IHttpContextAccessor httpContextAccessor;

    public AuditService(IAuditLogRepository auditLogRepository, IHttpContextAccessor httpContextAccessor)
    {
        this.auditLogRepository = auditLogRepository;
        this.httpContextAccessor = httpContextAccessor;
    }

    public Task LogAsync(string action, bool success, string actor, string details)
    {
        return auditLogRepository.AddAsync(new AuditLog
        {
            CreatedAt = DateTime.UtcNow,
            Action = action,
            Success = success,
            Actor = actor.Length > 100 ? actor[..100] : actor,
            IpAddress = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "",
            Details = details
        });
    }
}
