using Microsoft.AspNetCore.Mvc;
using Parking.Api.Dtos;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/vehicles")]
public class VehiclesController : ControllerBase
{
    private readonly IVehicleService vehicleService;

    public VehiclesController(IVehicleService vehicleService)
    {
        this.vehicleService = vehicleService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VehicleResponse>>> GetMyVehicles()
    {
        return Ok(await vehicleService.GetMyVehiclesAsync(this.GetUserId()));
    }

    [HttpPost]
    public async Task<ActionResult<VehicleResponse>> Add(AddVehicleRequest request)
    {
        var vehicle = await vehicleService.AddAsync(this.GetUserId(), request);
        if (vehicle == null)
        {
            return Conflict("You already have a vehicle with this plate number.");
        }
        return Ok(vehicle);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await vehicleService.DeleteAsync(this.GetUserId(), id);

        return result switch
        {
            DeleteVehicleResult.NotFound => NotFound("Vehicle not found."),
            DeleteVehicleResult.HasParkingHistory => Conflict("This vehicle was already used for parking, so it can't be deleted."),
            _ => NoContent()
        };
    }
}
