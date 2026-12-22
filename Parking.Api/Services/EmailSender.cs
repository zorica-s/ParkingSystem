using System.Net;
using System.Net.Mail;

namespace Parking.Api.Services;

// Sends e-mails with SMTP (System.Net.Mail).
// In development Email:PickupDirectory is set: e-mails are saved as .eml files in that folder
// (open them with Outlook / Mail), so no mail server is needed.
// For a real server set Email:SmtpHost / SmtpPort (and the password in user secrets).
public class EmailSender : IEmailSender
{
    private readonly IConfiguration config;
    private readonly IHostEnvironment environment;
    private readonly ILogger<EmailSender> logger;

    public EmailSender(IConfiguration config, IHostEnvironment environment, ILogger<EmailSender> logger)
    {
        this.config = config;
        this.environment = environment;
        this.logger = logger;
    }

    public async Task<bool> SendAsync(string to, string subject, string body)
    {
        try
        {
            using var message = new MailMessage(config["Email:From"]!, to, subject, body)
            {
                // UTF-8, so names with č, ć, š, ž, đ are shown correctly.
                SubjectEncoding = System.Text.Encoding.UTF8,
                BodyEncoding = System.Text.Encoding.UTF8
            };
            using var client = CreateClient();
            await client.SendMailAsync(message);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning("E-mail to {To} was not sent, it will be tried again: {Error}", to, ex.Message);
            return false;
        }
    }

    private SmtpClient CreateClient()
    {
        var pickupDirectory = config["Email:PickupDirectory"];
        if (!string.IsNullOrEmpty(pickupDirectory))
        {
            var folder = Path.Combine(environment.ContentRootPath, pickupDirectory);
            Directory.CreateDirectory(folder);
            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = folder
            };
        }

        var client = new SmtpClient(config["Email:SmtpHost"], config.GetValue("Email:SmtpPort", 587))
        {
            EnableSsl = config.GetValue("Email:EnableSsl", true)
        };
        var user = config["Email:User"];
        if (!string.IsNullOrEmpty(user))
        {
            client.Credentials = new NetworkCredential(user, config["Email:Password"]);
        }
        return client;
    }
}
