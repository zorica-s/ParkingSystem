using Psp.Api.Entities;
using Psp.Api.Services;

namespace Psp.Api.Plugins;

// Card payment: the bank creates a payment request and returns its card payment page.
public class CardPlugin : IPaymentPlugin
{
    private readonly IBankClient bankClient;

    public CardPlugin(IBankClient bankClient)
    {
        this.bankClient = bankClient;
    }

    public string Code => "CARD";

    public Task<(Guid PaymentId, string PaymentUrl)?> StartAsync(PaymentTransaction transaction)
    {
        return bankClient.CreatePaymentAsync(transaction, transaction.Client!.BankMerchantId, Code);
    }

    public Task<bool> RefundAsync(PaymentTransaction transaction)
    {
        return bankClient.RefundAsync(transaction.PaymentId!.Value);
    }
}
