using Bank.Api.Dtos;
using Bank.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bank.Api.Controllers;

[ApiController]
[Route("api/payments")]
[AllowAnonymous] // called by the PSP; checked with the API key instead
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
            return Unauthorized("Wrong merchant id or API key, or the amount can't be converted to RSD.");
        }
        return Ok(response);
    }

    // Called by the PSP to check the final status of a payment (e.g. QR payment, or the result didn't arrive).
    [HttpGet("{paymentId}/status")]
    public async Task<ActionResult<PaymentStatusResponse>> GetStatus(
        Guid paymentId, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var (result, response) = await paymentRequestService.GetStatusAsync(apiKey ?? "", paymentId);

        return result switch
        {
            PaymentStatusResult.Unauthorized => Unauthorized("Wrong API key."),
            PaymentStatusResult.NotFound => NotFound("Payment not found."),
            _ => Ok(response)
        };
    }

    // Called by the PSP when the client asks for a refund. The amount is not sent: the whole payment is refunded.
    [HttpPost("{paymentId}/refund")]
    public async Task<IActionResult> Refund(Guid paymentId, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        var result = await paymentRequestService.RefundAsync(apiKey ?? "", paymentId);

        return result switch
        {
            RefundResult.Unauthorized => Unauthorized("Wrong API key."),
            RefundResult.NotFound => NotFound("Payment not found."),
            RefundResult.NotPaid => Conflict("Only a successful payment can be refunded."),
            _ => Ok()
        };
    }
}
