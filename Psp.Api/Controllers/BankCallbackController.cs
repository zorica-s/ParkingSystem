using Microsoft.AspNetCore.Mvc;
using Psp.Api.Dtos;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

[ApiController]
[Route("api/bank")]
public class BankCallbackController : ControllerBase
{
    private readonly IPaymentResultService paymentResultService;

    public BankCallbackController(IPaymentResultService paymentResultService)
    {
        this.paymentResultService = paymentResultService;
    }

    // The bank sends the payment result here (STAN, GLOBAL_TRANSACTION_ID, ACQUIRER_TIMESTAMP).
    [HttpPost("callback")]
    public async Task<IActionResult> Callback(
        BankResultRequest request, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var status = await paymentResultService.HandleBankResultAsync(apiKey ?? "", request);

        return status switch
        {
            BankResultStatus.Unauthorized => Unauthorized("Wrong API key."),
            BankResultStatus.NotFound => NotFound("Transaction not found."),
            _ => Ok()
        };
    }
}
