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
}
