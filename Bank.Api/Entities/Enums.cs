namespace Bank.Api.Entities;

// Saved in the database as text (e.g. "SUCCESS"), see BankDbContext.

public enum PaymentType
{
    CARD,
    QR
}

public enum PaymentStatus
{
    CREATED,
    SUCCESS,
    FAILED,
    EXPIRED,
    REFUNDED
}
