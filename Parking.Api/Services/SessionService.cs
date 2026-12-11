using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class SessionService : ISessionService
{
    private readonly ISessionRepository sessionRepository;

    public SessionService(ISessionRepository sessionRepository)
    {
        this.sessionRepository = sessionRepository;
    }

    public async Task<MySessionsResponse> GetMySessionsAsync(Guid userId)
    {
        // Sessions whose end time has passed are set to EXPIRED first.
        // (A background job for this is added with the expiry notifications in KO.)
        await sessionRepository.ExpireEndedSessionsAsync();

        var sessions = await sessionRepository.GetByUserAsync(userId);
        return new MySessionsResponse
        {
            Active = [.. sessions.Where(s => s.Status == SessionStatus.ACTIVE).Select(ToResponse)],
            History = [.. sessions.Where(s => s.Status != SessionStatus.ACTIVE).Select(ToResponse)]
        };
    }

    private static SessionResponse ToResponse(ParkingSession session)
    {
        return new SessionResponse
        {
            Id = session.Id,
            ZoneName = session.Zone!.Name,
            PlateNumber = session.Vehicle!.PlateNumber,
            StartTime = session.StartTime,
            EndTime = session.EndTime,
            Status = session.Status.ToString(),
            ExtensionCount = session.ExtensionCount
        };
    }
}
