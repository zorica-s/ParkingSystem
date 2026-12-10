using Bank.Api.Dtos;
using Bank.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Bank.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentRequestService paymentRequestService;

    public PaymentsController(IPaymentRequestService paymentRequestService)
    {
        this.paymentRequestService = paymentRequestService;
    }

    // Called by the PSP. Returns PAYMENT_ID and PAYMENT_URL (the bank payment page).
    [HttpPost]
    public async Task<ActionResult<CreatePaymentResponse>> Create(
        CreatePaymentRequest request, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var response = await paymentRequestService.CreateAsync(apiKey ?? "", request);
        if (response == null)
        {
            return Unauthorized("Wrong merchant id or API key.");
        }
        return Ok(response);
    }
}
