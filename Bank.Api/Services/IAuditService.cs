namespace Bank.Api.Services;

public interface IAuditService
{
    // Never pass the full card number, CVV, password or API key.
    Task LogAsync(string action, bool success, string actor, string details);
}
