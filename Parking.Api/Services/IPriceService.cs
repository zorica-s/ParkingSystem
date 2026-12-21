using Parking.Api.Entities;

namespace Parking.Api.Services;

public interface IPriceService
{
    // Returns an error message if the zone rules don't allow this parking, or null if it is allowed.
    string? CheckZoneRules(Zone zone, int minutes, DateTime startTime);

    // Returns an error message if the session can't be extended by these minutes, or null if it can.
    string? CheckExtensionRules(Zone zone, ParkingSession session, int minutes, DateTime localNow);

    // How many minutes can still be bought, so the whole parking stays within the zone's maximum.
    int GetMaxExtensionMinutes(Zone zone, ParkingSession session);

    decimal CalculatePrice(Zone zone, int minutes);
}
