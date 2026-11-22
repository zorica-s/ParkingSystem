namespace Parking.Api.Dtos;

public class ZoneResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public decimal PricePerHour { get; set; }
    public string Currency { get; set; } = "";
    public int MinMinutes { get; set; }
    public int MaxMinutes { get; set; }
    public string ChargeFrom { get; set; } = "";
    public string ChargeTo { get; set; } = "";
    public bool ExtensionAllowed { get; set; }
    public int MaxExtensions { get; set; }
}
