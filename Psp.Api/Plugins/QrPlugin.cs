using Psp.Api.Entities;
using Psp.Api.Services;

namespace Psp.Api.Plugins;

// QR payment: the bank creates a payment request and returns its page with the IPS QR code.
// The user pays in the bank mobile app; the final status comes from the bank or from StatusCheckJob.
public class QrPlugin : IPaymentPlugin
{
    private readonly IBankClient bankClient;

    public QrPlugin(IBankClient bankClient)
    {
        this.bankClient = bankClient;
    }

    public string Code => "QR";

    public Task<(Guid PaymentId, string PaymentUrl)?> StartAsync(PaymentTransaction transaction)
    {
        return bankClient.CreatePaymentAsync(transaction, transaction.Client!.BankMerchantId, Code);
    }

    public Task<bool> RefundAsync(PaymentTransaction transaction)
    {
        return bankClient.RefundAsync(transaction.PaymentId!.Value);
    }
}
