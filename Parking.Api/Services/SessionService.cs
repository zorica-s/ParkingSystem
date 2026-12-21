using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class SessionService : ISessionService
{
    private readonly ISessionRepository sessionRepository;
    private readonly IPriceService priceService;

    public SessionService(ISessionRepository sessionRepository, IPriceService priceService)
    {
        this.sessionRepository = sessionRepository;
        this.priceService = priceService;
    }

    public async Task<MySessionsResponse> GetMySessionsAsync(Guid userId)
    {
        // Sessions whose end time has passed are set to EXPIRED first.
        // (A background job for this is added with the expiry notifications in KO.)
        await sessionRepository.ExpireEndedSessionsAsync();

        var sessions = await sessionRepository.GetByUserAsync(userId);
        return new MySessionsResponse
        {
            Active = [.. sessions.Where(s => s.Status == SessionStatus.ACTIVE).Select(ToActiveResponse)],
            History = [.. sessions.Where(s => s.Status != SessionStatus.ACTIVE).Select(ToResponse)]
        };
    }

    // For an active session the page also needs to know if it can be extended.
    // The shortest extension is checked: if that is allowed, the session can be extended.
    private SessionResponse ToActiveResponse(ParkingSession session)
    {
        var response = ToResponse(session);
        var zone = session.Zone!;

        response.ExtensionMessage = priceService.CheckExtensionRules(
            zone, session, PriceService.MinExtensionMinutes, DateTime.Now);
        response.CanExtend = response.ExtensionMessage == null;
        response.MinExtensionMinutes = PriceService.MinExtensionMinutes;
        response.MaxExtensionMinutes = priceService.GetMaxExtensionMinutes(zone, session);
        response.PricePerHour = zone.PricePerHour;
        response.Currency = zone.Currency;
        return response;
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
