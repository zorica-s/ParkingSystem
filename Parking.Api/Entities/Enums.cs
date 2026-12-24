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
    REFUND_PENDING,  // paid, but the parking couldn't be started or extended: the money has to be returned
    REFUNDED
}

public enum SessionStatus
{
    ACTIVE,
    EXPIRED
}
