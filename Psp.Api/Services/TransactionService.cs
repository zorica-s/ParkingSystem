using Psp.Api.Dtos;
using Psp.Api.Entities;
using Psp.Api.Plugins;
using Psp.Api.Repositories;
using Psp.Api.Security;

namespace Psp.Api.Services;

public class TransactionService : ITransactionService
{
    private readonly IClientRepository clientRepository;
    private readonly ITransactionRepository transactionRepository;
    private readonly IAuditLogRepository auditLogRepository;
    private readonly IEnumerable<IPaymentPlugin> plugins;
    private readonly IConfiguration config;

    public TransactionService(
        IClientRepository clientRepository,
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        IEnumerable<IPaymentPlugin> plugins,
        IConfiguration config)
    {
        this.clientRepository = clientRepository;
        this.transactionRepository = transactionRepository;
        this.auditLogRepository = auditLogRepository;
        this.plugins = plugins;
        this.config = config;
    }

    public async Task<(CreateTransactionStatus Status, CreateTransactionResponse? Response)> CreateAsync(
        string apiKey, CreateTransactionRequest request)
    {
        // The client is identified by MERCHANT_ID and must send its API key.
        var client = await clientRepository.GetByMerchantIdAsync(request.MerchantId);
        if (client == null || !ApiKeyHasher.Matches(apiKey, client.ApiKeyHash))
        {
            return (CreateTransactionStatus.Unauthorized, null);
        }

        // Same order sent again (e.g. double click on Pay): return the existing transaction.
        var existing = await transactionRepository.GetByOrderAsync(client.Id, request.MerchantOrderId);
        if (existing != null)
        {
            return UseExisting(existing, request);
        }

        var transaction = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            ClientId = client.Id,
            MerchantOrderId = request.MerchantOrderId,
            MerchantTimestamp = request.MerchantTimestamp,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = TransactionStatus.CREATED,
            CreatedAt = DateTime.UtcNow
        };

        if (!await transactionRepository.TryAddAsync(transaction))
        {
            // A double click: the other request saved the transaction a moment earlier, so it is returned.
            existing = await transactionRepository.GetByOrderAsync(client.Id, request.MerchantOrderId);
            return UseExisting(existing!, request);
        }

        await auditLogRepository.AddAsync("TRANSACTION_CREATED",
            $"Transaction {transaction.Id}, client {client.MerchantId}, order {request.MerchantOrderId}, {request.Amount} {request.Currency}");

        return (CreateTransactionStatus.Created, ToResponse(transaction));
    }

    public async Task<(TransactionStatusResult Result, TransactionStatusResponse? Response)> GetStatusAsync(
        string apiKey, string merchantId, Guid merchantOrderId)
    {
        var client = await clientRepository.GetByMerchantIdAsync(merchantId);
        if (client == null || !ApiKeyHasher.Matches(apiKey, client.ApiKeyHash))
        {
            return (TransactionStatusResult.Unauthorized, null);
        }

        // Only the client's own orders can be found.
        var transaction = await transactionRepository.GetByOrderAsync(client.Id, merchantOrderId);
        if (transaction == null)
        {
            return (TransactionStatusResult.NotFound, null);
        }

        return (TransactionStatusResult.Found, new TransactionStatusResponse
        {
            MerchantOrderId = transaction.MerchantOrderId,
            Status = transaction.Status.ToString(),
            GlobalTransactionId = transaction.GlobalTransactionId,
            AcquirerTimestamp = transaction.AcquirerTimestamp
        });
    }

    public async Task<RefundResult> RefundAsync(string apiKey, string merchantId, Guid merchantOrderId)
    {
        var client = await clientRepository.GetByMerchantIdAsync(merchantId);
        if (client == null || !ApiKeyHasher.Matches(apiKey, client.ApiKeyHash))
        {
            return RefundResult.Unauthorized;
        }

        var transaction = await transactionRepository.GetByOrderAsync(client.Id, merchantOrderId);
        if (transaction == null)
        {
            return RefundResult.NotFound;
        }
        if (transaction.Status == TransactionStatus.REFUNDED)
        {
            return RefundResult.Refunded;
        }
        if (transaction.Status != TransactionStatus.SUCCESS)
        {
            return RefundResult.NotPaid;
        }

        // The money goes back the same way it was paid, so the plug-in of that payment method does the refund.
        var plugin = plugins.First(p => p.Code == transaction.PaymentMethod!.Code);
        if (!await plugin.RefundAsync(transaction))
        {
            return RefundResult.BankFailed;
        }

        transaction.Status = TransactionStatus.REFUNDED;
        if (await transactionRepository.TrySaveAsync())
        {
            await auditLogRepository.AddAsync("TRANSACTION_REFUNDED",
                $"Transaction {transaction.Id}, GLOBAL_TRANSACTION_ID {transaction.GlobalTransactionId}, {transaction.Amount} {transaction.Currency}");
        }
        return RefundResult.Refunded;
    }

    private (CreateTransactionStatus Status, CreateTransactionResponse? Response) UseExisting(
        PaymentTransaction existing, CreateTransactionRequest request)
    {
        // The amount of an order can't change (special case 1).
        if (existing.Amount != request.Amount || existing.Currency != request.Currency)
        {
            return (CreateTransactionStatus.AmountChanged, null);
        }
        return (CreateTransactionStatus.Created, ToResponse(existing));
    }

    private CreateTransactionResponse ToResponse(PaymentTransaction transaction)
    {
        return new CreateTransactionResponse
        {
            TransactionId = transaction.Id,
            CheckoutUrl = $"{config["PublicUrl"]}/checkout/{transaction.Id}"
        };
    }
}
