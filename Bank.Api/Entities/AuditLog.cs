namespace Bank.Api.Entities;

// Log of security events (PCI DSS requirement 10): who did what, when, from where and with what result.
// Never contains the full card number, CVV, passwords or API keys. Rows are only added, never changed or deleted.
public class AuditLog
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Action { get; set; } = "";
    public bool Success { get; set; }

    // Username, merchant id or the last 4 digits of the card.
    public string Actor { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public string Details { get; set; } = "";
}
