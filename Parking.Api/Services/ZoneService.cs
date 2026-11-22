using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class ZoneService : IZoneService
{
    private readonly IZoneRepository zoneRepository;

    public ZoneService(IZoneRepository zoneRepository)
    {
        this.zoneRepository = zoneRepository;
    }

    public async Task<List<ZoneResponse>> GetZonesAsync()
    {
        var zones = await zoneRepository.GetAllAsync();
        return [.. zones.Select(ToResponse)];
    }

    private static ZoneResponse ToResponse(Zone zone)
    {
        return new ZoneResponse
        {
            Id = zone.Id,
            Name = zone.Name,
            Address = zone.Address,
            PricePerHour = zone.PricePerHour,
            Currency = zone.Currency,
            MinMinutes = zone.MinMinutes,
            MaxMinutes = zone.MaxMinutes,
            ChargeFrom = zone.ChargeFrom.ToString("HH:mm"),
            ChargeTo = zone.ChargeTo.ToString("HH:mm"),
            ExtensionAllowed = zone.ExtensionAllowed,
            MaxExtensions = zone.MaxExtensions
        };
    }
}
