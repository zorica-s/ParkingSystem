namespace Parking.Api.Entities;

// One payment = one order. An extension is also an order, linked to an existing session.
public class ParkingOrder
{
    public Guid Id { get; set; }

    // Sent to the PSP as MERCHANT_ORDER_ID.
    public Guid MerchantOrderId { get; set; }

    public Guid UserId { get; set; }
    public Guid ZoneId { get; set; }
    public Guid VehicleId { get; set; }

    // Empty for an INITIAL order until it is paid and the session is created.
    public Guid? SessionId { get; set; }

    public OrderType Type { get; set; }
    public int Minutes { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public OrderStatus Status { get; set; }

    public string? GlobalTransactionId { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Last click on Pay. The status check asks the PSP only a while after it,
    // so it doesn't ask while the transaction is just being created.
    public DateTime? PaymentStartedAt { get; set; }

    public AppUser? User { get; set; }
    public Zone? Zone { get; set; }
    public Vehicle? Vehicle { get; set; }
    public ParkingSession? Session { get; set; }
}
