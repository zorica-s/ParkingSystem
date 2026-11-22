using Parking.Api.Entities;

namespace Parking.Api.Services;

// Price and zone rules are only calculated here, on the backend (see system design 1.5).
public class PriceService : IPriceService
{
    public string? CheckZoneRules(Zone zone, int minutes, DateTime startTime)
    {
        if (minutes < zone.MinMinutes || minutes > zone.MaxMinutes)
        {
            return $"Duration in this zone must be between {zone.MinMinutes} and {zone.MaxMinutes} minutes.";
        }

        // Parking can be started only during the charging hours of the zone.
        var time = TimeOnly.FromDateTime(startTime);
        if (time < zone.ChargeFrom || time > zone.ChargeTo)
        {
            return $"Parking in this zone can be started only between {zone.ChargeFrom:HH:mm} and {zone.ChargeTo:HH:mm}.";
        }

        return null;
    }

    public decimal CalculatePrice(Zone zone, int minutes)
    {
        return Math.Round(zone.PricePerHour * minutes / 60, 2);
    }
}
