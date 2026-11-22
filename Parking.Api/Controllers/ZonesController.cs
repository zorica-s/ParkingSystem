using Microsoft.AspNetCore.Mvc;
using Parking.Api.Dtos;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/zones")]
public class ZonesController : ControllerBase
{
    private readonly IZoneService zoneService;

    public ZonesController(IZoneService zoneService)
    {
        this.zoneService = zoneService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ZoneResponse>>> GetZones()
    {
        return Ok(await zoneService.GetZonesAsync());
    }
}
