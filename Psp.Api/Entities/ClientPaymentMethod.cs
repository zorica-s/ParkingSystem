namespace Psp.Api.Entities;

// Which payment methods a client uses (shown on the checkout page).
public class ClientPaymentMethod
{
    public Guid ClientId { get; set; }
    public Guid PaymentMethodId { get; set; }
    public bool IsActive { get; set; }

    public Client? Client { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
}
