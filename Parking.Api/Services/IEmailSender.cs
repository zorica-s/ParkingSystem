namespace Parking.Api.Services;

public interface IEmailSender
{
    // Returns false if the e-mail could not be sent (it is tried again later).
    Task<bool> SendAsync(string to, string subject, string body);
}
