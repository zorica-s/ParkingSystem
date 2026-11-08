namespace Parking.Api.Entities;

public class ParkingSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid VehicleId { get; set; }
    public Guid ZoneId { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public SessionStatus Status { get; set; }
    public int ExtensionCount { get; set; }

    // When to send the "parking expires soon" e-mail.
    public DateTime NotifyAt { get; set; }
    public bool NotificationSent { get; set; }

    public AppUser? User { get; set; }
    public Vehicle? Vehicle { get; set; }
    public Zone? Zone { get; set; }
    public List<ParkingOrder> Orders { get; set; } = new();
    public List<SessionStatusHistory> History { get; set; } = new();
}
