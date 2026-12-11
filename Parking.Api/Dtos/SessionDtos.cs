namespace Parking.Api.Dtos;

public class SessionResponse
{
    public Guid Id { get; set; }
    public string ZoneName { get; set; } = "";
    public string PlateNumber { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = "";
    public int ExtensionCount { get; set; }
}

public class MySessionsResponse
{
    public List<SessionResponse> Active { get; set; } = new();
    public List<SessionResponse> History { get; set; } = new();
}
