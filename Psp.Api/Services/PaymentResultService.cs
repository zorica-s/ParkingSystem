using Psp.Api.Dtos;
using Psp.Api.Entities;
using Psp.Api.Repositories;
using Psp.Api.Security;

namespace Psp.Api.Services;

public class PaymentResultService : IPaymentResultService
{
    // How long the user can choose a payment method on the checkout page (system design 1.5).
    private static readonly TimeSpan ChooseMethodTime = TimeSpan.FromMinutes(15);

    // The bank is asked for the payment link with a 10 s timeout, so after 2 minutes the link will not come.
    private static readonly TimeSpan BankLinkTime = TimeSpan.FromMinutes(2);

    private readonly ITransactionRepository transactionRepository;
    private readonly IAuditLogRepository auditLogRepository;
    private readonly IClientNotifier clientNotifier;
    private readonly IBankClient bankClient;
    private readonly IConfiguration config;

    public PaymentResultService(
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        IClientNotifier clientNotifier,
        IBankClient bankClient,
        IConfiguration config)
    {
        this.transactionRepository = transactionRepository;
        this.auditLogRepository = auditLogRepository;
        this.clientNotifier = clientNotifier;
        this.bankClient = bankClient;
        this.config = config;
    }

    public async Task<BankResultStatus> HandleBankResultAsync(string apiKey, BankResultRequest request)
    {
        // The request must come from the bank (API key from the bank).
        if (!ApiKeyHasher.Matches(apiKey, config["Bank:CallbackKeyHash"] ?? ""))
        {
            return BankResultStatus.Unauthorized;
        }

        var transaction = await transactionRepository.GetByPaymentIdAsync(request.PaymentId);
        if (transaction == null || transaction.Stan != request.Stan)
        {
            return BankResultStatus.NotFound;
        }

        await SaveResultAsync(transaction, request);
        return BankResultStatus.Handled;
    }

    public async Task CheckPendingAsync()
    {
        foreach (var transaction in await transactionRepository.GetPendingWithPaymentAsync(50))
        {
            var result = await bankClient.GetStatusAsync(transaction.PaymentId!.Value);

            // CREATED = the user hasn't paid yet, null = the bank is not reachable: try again next time.
            if (result == null || result.Status == "CREATED")
            {
                continue;
            }

            // NOT_FOUND = the bank doesn't know this payment, so it can't be paid: it becomes FAILED.
            if (result.Status != "NOT_FOUND" && result.Stan != transaction.Stan)
            {
                continue;
            }

            await SaveResultAsync(transaction, result);
        }
    }

    public async Task CloseAbandonedAsync()
    {
        var now = DateTime.UtcNow;
        foreach (var transaction in await transactionRepository.GetAbandonedAsync(now - ChooseMethodTime, now - BankLinkTime, 50))
        {
            // In both cases the user never got the bank page, so nothing could be paid.
            await FinishAsync(transaction, transaction.Status == TransactionStatus.CREATED
                ? TransactionStatus.EXPIRED
                : TransactionStatus.FAILED);
        }
    }

    // Saves the bank's result. Used by the bank's message and by the status check.
    private async Task SaveResultAsync(PaymentTransaction transaction, BankResultRequest request)
    {
        // A final status is not changed again (the same result sent twice does nothing).
        if (transaction.Status != TransactionStatus.PENDING)
        {
            return;
        }

        transaction.GlobalTransactionId = request.GlobalTransactionId;
        transaction.AcquirerTimestamp = request.AcquirerTimestamp;
        await FinishAsync(transaction, request.Status switch
        {
            "SUCCESS" => TransactionStatus.SUCCESS,
            "EXPIRED" => TransactionStatus.EXPIRED,
            _ => TransactionStatus.FAILED
        });
    }

    // Saves the final status and sends it to the client.
    private async Task FinishAsync(PaymentTransaction transaction, TransactionStatus status)
    {
        transaction.Status = status;

        // The bank's message and the status check can come at the same moment: only the first one is saved,
        // and only that one sends the status to the client.
        if (!await transactionRepository.TrySaveAsync())
        {
            return;
        }

        await auditLogRepository.AddAsync($"TRANSACTION_{transaction.Status}",
            $"Transaction {transaction.Id}, STAN {transaction.Stan}, GLOBAL_TRANSACTION_ID {transaction.GlobalTransactionId}");

        // Send the status to the client (Parking activates the session on SUCCESS).
        // If it doesn't arrive, the client asks for it (GET api/transactions/{merchantOrderId}/status).
        var delivered = await clientNotifier.SendStatusAsync(transaction);
        if (!delivered)
        {
            await auditLogRepository.AddAsync("STATUS_NOT_DELIVERED", $"Transaction {transaction.Id}");
        }
    }

    public async Task<string?> GetReturnUrlAsync(Guid paymentId)
    {
        var transaction = await transactionRepository.GetByPaymentIdAsync(paymentId);
        if (transaction == null)
        {
            return null;
        }

        var client = transaction.Client!;
        var url = transaction.Status switch
        {
            TransactionStatus.SUCCESS => client.SuccessUrl,
            TransactionStatus.FAILED or TransactionStatus.EXPIRED or TransactionStatus.REFUNDED => client.FailedUrl,

            // No final status yet (e.g. the bank's message didn't arrive): technical error page.
            _ => client.ErrorUrl
        };

        return $"{url}?orderId={transaction.MerchantOrderId}";
    }
}
