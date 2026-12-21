using Parking.Api.Entities;

namespace Parking.Api.Services;

// Price and zone rules are only calculated here, on the backend (see system design 1.5).
public class PriceService : IPriceService
{
    // The shortest extension that can be bought.
    public const int MinExtensionMinutes = 15;

    public string? CheckZoneRules(Zone zone, int minutes, DateTime startTime)
    {
        if (minutes < zone.MinMinutes || minutes > zone.MaxMinutes)
        {
            return $"Duration in this zone must be between {zone.MinMinutes} and {zone.MaxMinutes} minutes.";
        }

        if (!IsInChargingHours(zone, startTime))
        {
            return $"Parking in this zone can be started only between {zone.ChargeFrom:HH:mm} and {zone.ChargeTo:HH:mm}.";
        }

        return null;
    }

    public string? CheckExtensionRules(Zone zone, ParkingSession session, int minutes, DateTime localNow)
    {
        if (!zone.ExtensionAllowed)
        {
            return "Extension is not allowed in this zone.";
        }

        if (session.Status != SessionStatus.ACTIVE || session.EndTime <= DateTime.UtcNow)
        {
            return "Only an active parking can be extended.";
        }

        if (session.ExtensionCount >= zone.MaxExtensions)
        {
            return $"This parking was already extended {zone.MaxExtensions} times, which is the maximum in this zone.";
        }

        var maxMinutes = GetMaxExtensionMinutes(zone, session);
        if (maxMinutes < MinExtensionMinutes)
        {
            return $"The maximum parking time in this zone ({zone.MaxMinutes} min) is reached.";
        }

        if (!IsInChargingHours(zone, localNow))
        {
            return $"Parking in this zone can be extended only between {zone.ChargeFrom:HH:mm} and {zone.ChargeTo:HH:mm}.";
        }

        if (minutes < MinExtensionMinutes || minutes > maxMinutes)
        {
            return $"You can extend this parking by {MinExtensionMinutes} to {maxMinutes} minutes.";
        }

        return null;
    }

    public int GetMaxExtensionMinutes(Zone zone, ParkingSession session)
    {
        var bought = (int)Math.Round((session.EndTime - session.StartTime).TotalMinutes);
        return Math.Max(0, zone.MaxMinutes - bought);
    }

    public decimal CalculatePrice(Zone zone, int minutes)
    {
        return Math.Round(zone.PricePerHour * minutes / 60, 2);
    }

    // Charging hours are local time (Serbia).
    private static bool IsInChargingHours(Zone zone, DateTime localTime)
    {
        var time = TimeOnly.FromDateTime(localTime);
        return time >= zone.ChargeFrom && time <= zone.ChargeTo;
    }
}
