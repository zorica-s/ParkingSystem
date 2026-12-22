using System.ComponentModel.DataAnnotations;

namespace Parking.Api.Dtos;

public class UserSettingsDto
{
    // How many minutes before the end of parking the e-mail is sent.
    [Range(1, 60, ErrorMessage = "The notification time must be between 1 and 60 minutes.")]
    public int NotifyMinutesBefore { get; set; }
}
