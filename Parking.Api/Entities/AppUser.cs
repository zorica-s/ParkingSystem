namespace Parking.Api.Entities;

public class AppUser
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public int NotifyMinutesBefore { get; set; } = 5;

    public List<Vehicle> Vehicles { get; set; } = new();
}
