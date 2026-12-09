using Psp.Api.Dtos;

namespace Psp.Api.Services;

public enum CreateTransactionStatus
{
    Created,
    Unauthorized,
    AmountChanged
}

public interface ITransactionService
{
    Task<(CreateTransactionStatus Status, CreateTransactionResponse? Response)> CreateAsync(
        string apiKey, CreateTransactionRequest request);
}
