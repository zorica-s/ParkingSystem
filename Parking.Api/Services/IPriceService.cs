using Parking.Api.Entities;

namespace Parking.Api.Services;

public interface IPriceService
{
    // Returns an error message if the zone rules don't allow this parking, or null if it is allowed.
    string? CheckZoneRules(Zone zone, int minutes, DateTime startTime);

    decimal CalculatePrice(Zone zone, int minutes);
}
