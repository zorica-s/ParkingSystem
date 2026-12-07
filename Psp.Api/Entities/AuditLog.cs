namespace Psp.Api.Entities;

// Log of important events, e.g. payment status changes. Never contains card data.
public class AuditLog
{
    public long Id { get; set; }
    public string Action { get; set; } = "";
    public string Details { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
