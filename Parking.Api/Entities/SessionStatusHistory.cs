namespace Parking.Api.Entities;

public class SessionStatusHistory
{
    public long Id { get; set; }
    public Guid SessionId { get; set; }
    public string OldStatus { get; set; } = "";
    public string NewStatus { get; set; } = "";
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }

    public ParkingSession? Session { get; set; }
}
