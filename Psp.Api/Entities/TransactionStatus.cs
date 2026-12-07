namespace Psp.Api.Entities;

// Saved in the database as text (e.g. "PENDING"), see PspDbContext.
public enum TransactionStatus
{
    CREATED,
    PENDING,
    SUCCESS,
    FAILED,
    EXPIRED,
    REFUNDED
}
