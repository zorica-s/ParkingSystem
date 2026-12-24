using Microsoft.AspNetCore.Mvc;
using Psp.Api.Dtos;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/transactions")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService transactionService;

    public TransactionsController(ITransactionService transactionService)
    {
        this.transactionService = transactionService;
    }

    // Called by the client (e.g. Parking) to start a payment. Returns the checkout page link.
    [HttpPost]
    public async Task<ActionResult<CreateTransactionResponse>> Create(
        CreateTransactionRequest request, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var (status, response) = await transactionService.CreateAsync(apiKey ?? "", request);

        return status switch
        {
            CreateTransactionStatus.Unauthorized => Unauthorized("Wrong merchant id or API key."),
            CreateTransactionStatus.AmountChanged => Conflict("This order already has a transaction with a different amount."),
            _ => Ok(response)
        };
    }

    // Called by the client to check the status of its order (e.g. the PSP's message didn't arrive).
    [HttpGet("{merchantOrderId}/status")]
    public async Task<ActionResult<TransactionStatusResponse>> GetStatus(
        Guid merchantOrderId, [FromQuery] string merchantId, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var (result, response) = await transactionService.GetStatusAsync(apiKey ?? "", merchantId, merchantOrderId);

        return result switch
        {
            TransactionStatusResult.Unauthorized => Unauthorized("Wrong merchant id or API key."),
            TransactionStatusResult.NotFound => NotFound("Transaction not found."),
            _ => Ok(response)
        };
    }

    // Called by the client when the order was paid, but the service can't be given (e.g. the parking was not activated).
    [HttpPost("{merchantOrderId}/refund")]
    public async Task<IActionResult> Refund(
        Guid merchantOrderId, [FromQuery] string merchantId, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var result = await transactionService.RefundAsync(apiKey ?? "", merchantId, merchantOrderId);

        return result switch
        {
            RefundResult.Unauthorized => Unauthorized("Wrong merchant id or API key."),
            RefundResult.NotFound => NotFound("Transaction not found."),
            RefundResult.NotPaid => Conflict("Only a successful payment can be refunded."),
            RefundResult.BankFailed => StatusCode(StatusCodes.Status502BadGateway, "The bank didn't confirm the refund. Try again later."),
            _ => Ok()
        };
    }
}
