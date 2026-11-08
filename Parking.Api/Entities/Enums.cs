namespace Parking.Api.Entities;

// Enums are saved in the database as text (e.g. "PENDING"), see ParkingDbContext.

public enum OrderType
{
    INITIAL,
    EXTENSION
}

public enum OrderStatus
{
    CREATED,
    PENDING,
    PAID,
    FAILED,
    REFUNDED
}

public enum SessionStatus
{
    ACTIVE,
    EXPIRED
}
