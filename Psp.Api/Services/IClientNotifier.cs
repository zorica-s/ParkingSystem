using Psp.Api.Entities;

namespace Psp.Api.Services;

public interface IClientNotifier
{
    // Sends the payment status to the client's StatusUrl (e.g. Parking). Returns false if it failed.
    Task<bool> SendStatusAsync(PaymentTransaction transaction);
}
