using System.ComponentModel.DataAnnotations;

namespace Parking.Api.Dtos;

public class CreateOrderRequest
{
    [Required] public Guid ZoneId { get; set; }
    [Required] public Guid VehicleId { get; set; }
    [Required] public int Minutes { get; set; }
}

public class StartPaymentResponse
{
    public string CheckoutUrl { get; set; } = "";
}

public class OrderResponse
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public string ZoneName { get; set; } = "";
    public string PlateNumber { get; set; } = "";
    public int Minutes { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    // Set when the order is paid and the parking session is active.
    public DateTime? ParkingEndTime { get; set; }
}

public class CreateExtensionRequest
{
    [Required] public Guid SessionId { get; set; }
    [Required] public int Minutes { get; set; }
}
