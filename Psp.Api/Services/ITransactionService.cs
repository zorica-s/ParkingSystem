using Psp.Api.Dtos;

namespace Psp.Api.Services;

public enum CreateTransactionStatus
{
    Created,
    Unauthorized,
    AmountChanged
}

public enum TransactionStatusResult
{
    Found,
    Unauthorized,
    NotFound
}

public interface ITransactionService
{
    Task<(CreateTransactionStatus Status, CreateTransactionResponse? Response)> CreateAsync(
        string apiKey, CreateTransactionRequest request);

    // The client asks for the status of its order (e.g. the PSP's message didn't arrive).
    Task<(TransactionStatusResult Result, TransactionStatusResponse? Response)> GetStatusAsync(
        string apiKey, string merchantId, Guid merchantOrderId);
}
