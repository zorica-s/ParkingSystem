using System.Security.Cryptography;
using Psp.Api.Entities;
using Psp.Api.Plugins;
using Psp.Api.Repositories;

namespace Psp.Api.Services;

public class CheckoutService : ICheckoutService
{
    private readonly ITransactionRepository transactionRepository;
    private readonly IAuditLogRepository auditLogRepository;
    private readonly IEnumerable<IPaymentPlugin> plugins;

    public CheckoutService(
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        IEnumerable<IPaymentPlugin> plugins)
    {
        this.transactionRepository = transactionRepository;
        this.auditLogRepository = auditLogRepository;
        this.plugins = plugins;
    }

    public async Task<CheckoutView?> GetAsync(Guid transactionId)
    {
        var transaction = await transactionRepository.GetByIdAsync(transactionId);
        if (transaction == null)
        {
            return null;
        }

        return new CheckoutView
        {
            TransactionId = transaction.Id,
            ClientName = transaction.Client!.Name,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Status = transaction.Status.ToString(),

            // Only the payment methods this client uses and that are active.
            PaymentMethods = transaction.Client.PaymentMethods
                .Where(p => p.IsActive)
                .Select(p => (p.PaymentMethod!.Code, p.PaymentMethod.Name))
                .ToList()
        };
    }

    public async Task<(string? RedirectUrl, string? Message)> ChooseMethodAsync(Guid transactionId, string methodCode)
    {
        var transaction = await transactionRepository.GetByIdAsync(transactionId);
        if (transaction == null)
        {
            return (null, "Payment not found.");
        }

        // The user went back and chose again: continue with the bank page that already exists.
        if (transaction.Status == TransactionStatus.PENDING && transaction.PaymentUrl != null)
        {
            return (transaction.PaymentUrl, null);
        }

        if (transaction.Status != TransactionStatus.CREATED)
        {
            return (null, "This payment has already been started.");
        }

        var method = transaction.Client!.PaymentMethods
            .FirstOrDefault(p => p.IsActive && p.PaymentMethod!.Code == methodCode)?.PaymentMethod;
        if (method == null)
        {
            return (null, "This payment method is not available.");
        }

        // The plug-in that handles this payment method (registered in Program.cs).
        var plugin = plugins.FirstOrDefault(p => p.Code == method.Code);
        if (plugin == null)
        {
            return (null, "This payment method is not available yet.");
        }

        // STAN and PSP_TIMESTAMP identify the payment between the PSP and the bank (Table 2).
        // The transaction is set to PENDING before the bank is called (see system design 1.5).
        transaction.PaymentMethodId = method.Id;
        transaction.Stan = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        transaction.PspTimestamp = DateTime.UtcNow;
        transaction.Status = TransactionStatus.PENDING;
        if (!await transactionRepository.TrySaveAsync())
        {
            // A double click: the other request already started the payment.
            return (null, "This payment has already been started.");
        }
        await auditLogRepository.AddAsync("TRANSACTION_PENDING",
            $"Transaction {transaction.Id}, method {method.Code}, STAN {transaction.Stan}");

        var bankPayment = await plugin.StartAsync(transaction);
        if (bankPayment == null)
        {
            // Technical error: the user goes to the client's ERROR_URL, the transaction stays PENDING.
            return ($"{transaction.Client.ErrorUrl}?orderId={transaction.MerchantOrderId}", null);
        }

        transaction.PaymentId = bankPayment.Value.PaymentId;
        transaction.PaymentUrl = bankPayment.Value.PaymentUrl;
        await transactionRepository.SaveAsync();

        return (transaction.PaymentUrl, null);
    }
}
