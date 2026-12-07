namespace Psp.Api.Entities;

public class PaymentMethod
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";   // CARD, QR
    public string Name { get; set; } = "";
}
