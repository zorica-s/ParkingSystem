using Parking.Api.Dtos;

namespace Parking.Api.Services;

public interface IZoneService
{
    Task<List<ZoneResponse>> GetZonesAsync();
}
