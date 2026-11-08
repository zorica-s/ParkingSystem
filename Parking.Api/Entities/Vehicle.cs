namespace Parking.Api.Entities;

public class Vehicle
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string PlateNumber { get; set; } = "";

    public AppUser? User { get; set; }
}
