namespace Parking.Api.Services;

public interface IExpiryNotificationService
{
    // One run of the background job: sets ended sessions to EXPIRED
    // and sends the "parking expires soon" e-mails that are due.
    Task CheckSessionsAsync();
}
