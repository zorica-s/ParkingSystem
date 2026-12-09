using Psp.Api.Dtos;
using Psp.Api.Entities;
using Psp.Api.Repositories;
using Psp.Api.Security;

namespace Psp.Api.Services;

public class TransactionService : ITransactionService
{
    private readonly IClientRepository clientRepository;
    private readonly ITransactionRepository transactionRepository;
    private readonly IAuditLogRepository auditLogRepository;
    private readonly IConfiguration config;

    public TransactionService(
        IClientRepository clientRepository,
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        IConfiguration config)
    {
        this.clientRepository = clientRepository;
        this.transactionRepository = transactionRepository;
        this.auditLogRepository = auditLogRepository;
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
            // The amount of an order can't change (special case 1).
            if (existing.Amount != request.Amount || existing.Currency != request.Currency)
            {
                return (CreateTransactionStatus.AmountChanged, null);
            }
            return (CreateTransactionStatus.Created, ToResponse(existing));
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

        await transactionRepository.AddAsync(transaction);
        await auditLogRepository.AddAsync("TRANSACTION_CREATED",
            $"Transaction {transaction.Id}, client {client.MerchantId}, order {request.MerchantOrderId}, {request.Amount} {request.Currency}");

        return (CreateTransactionStatus.Created, ToResponse(transaction));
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
