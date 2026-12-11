using System.ComponentModel.DataAnnotations;

namespace Psp.Api.Dtos;

// Payment result that the bank sends to the PSP (specification, card payment step 6).
// The API key is in the X-Api-Key header.
public class BankResultRequest
{
    [Required] public Guid PaymentId { get; set; }
    [Required] public string Stan { get; set; } = "";
    [Required] public string Status { get; set; } = "";   // SUCCESS or FAILED
    public string? GlobalTransactionId { get; set; }
    public DateTime? AcquirerTimestamp { get; set; }
}
