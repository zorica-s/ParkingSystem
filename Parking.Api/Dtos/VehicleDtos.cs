using System.ComponentModel.DataAnnotations;

namespace Parking.Api.Dtos;

public class AddVehicleRequest
{
    [Required] public string PlateNumber { get; set; } = "";
}

public class VehicleResponse
{
    public Guid Id { get; set; }
    public string PlateNumber { get; set; } = "";
}
