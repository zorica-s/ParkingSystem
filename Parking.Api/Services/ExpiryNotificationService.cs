using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

// Specification: notify the user before the parking expires (vehicle, zone, end time,
// and a link for extension if the zone allows it).
public class ExpiryNotificationService : IExpiryNotificationService
{
    private readonly ISessionRepository sessionRepository;
    private readonly IPriceService priceService;
    private readonly IEmailSender emailSender;
    private readonly IConfiguration config;
    private readonly ILogger<ExpiryNotificationService> logger;

    public ExpiryNotificationService(
        ISessionRepository sessionRepository,
        IPriceService priceService,
        IEmailSender emailSender,
        IConfiguration config,
        ILogger<ExpiryNotificationService> logger)
    {
        this.sessionRepository = sessionRepository;
        this.priceService = priceService;
        this.emailSender = emailSender;
        this.config = config;
        this.logger = logger;
    }

    public async Task CheckSessionsAsync()
    {
        await sessionRepository.ExpireEndedSessionsAsync();

        foreach (var session in await sessionRepository.GetToNotifyAsync(DateTime.UtcNow, 50))
        {
            // NotificationSent is set only if the e-mail was sent, otherwise it is tried again next time.
            if (await emailSender.SendAsync(session.User!.Email, Subject(session), Body(session)))
            {
                await sessionRepository.MarkNotificationSentAsync(session.Id, session.EndTime);
                logger.LogInformation("Expiry notification for session {SessionId} sent to {Email}", session.Id, session.User.Email);
            }
        }
    }

    private static string Subject(ParkingSession session)
    {
        return $"Your parking for {session.Vehicle!.PlateNumber} expires at {LocalTime(session.EndTime):HH:mm}";
    }

    private string Body(ParkingSession session)
    {
        var lines = new List<string>
        {
            $"Hello {session.User!.FullName},",
            "",
            "your parking expires soon.",
            "",
            $"Vehicle: {session.Vehicle!.PlateNumber}",
            $"Zone: {session.Zone!.Name} ({session.Zone.Address})",
            $"Ends at: {LocalTime(session.EndTime):dd.MM.yyyy HH:mm}",
            ""
        };

        var extensionError = priceService.CheckExtensionRules(
            session.Zone, session, PriceService.MinExtensionMinutes, DateTime.Now);
        if (extensionError == null)
        {
            lines.Add($"You can extend the parking here: {config["Notifications:WebUrl"]}/parking");
        }
        else
        {
            lines.Add($"The parking can't be extended: {extensionError}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    // Times are saved in UTC; the e-mail shows the local time (Serbia).
    private static DateTime LocalTime(DateTime utc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZoneInfo.Local);
    }
}
