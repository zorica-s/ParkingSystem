using System.ComponentModel.DataAnnotations;

namespace Parking.Api.Dtos;

// Payment status that the PSP sends to the Parking system (server to server).
public class PaymentStatusRequest
{
    [Required] public Guid MerchantOrderId { get; set; }
    [Required] public string Status { get; set; } = "";   // SUCCESS, FAILED, EXPIRED
    public string? GlobalTransactionId { get; set; }
    public DateTime? AcquirerTimestamp { get; set; }
}
