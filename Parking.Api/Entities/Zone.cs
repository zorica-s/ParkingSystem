namespace Parking.Api.Entities;

public class Zone
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public decimal PricePerHour { get; set; }
    public string Currency { get; set; } = "";
    public int MinMinutes { get; set; }
    public int MaxMinutes { get; set; }

    // Charging hours of the zone.
    public TimeOnly ChargeFrom { get; set; }
    public TimeOnly ChargeTo { get; set; }

    public bool ExtensionAllowed { get; set; }
    public int MaxExtensions { get; set; }
}
