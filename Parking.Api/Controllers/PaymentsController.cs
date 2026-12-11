using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parking.Api.Dtos;
using Parking.Api.Security;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/payments")]
[AllowAnonymous] // called by the PSP, not by a logged-in user; checked with the API key instead
public class PaymentsController : ControllerBase
{
    private readonly IPaymentStatusService paymentStatusService;
    private readonly IConfiguration config;

    public PaymentsController(IPaymentStatusService paymentStatusService, IConfiguration config)
    {
        this.paymentStatusService = paymentStatusService;
        this.config = config;
    }

    // The PSP sends the payment status here (StatusUrl of the client in the PSP).
    [HttpPost("status")]
    public async Task<IActionResult> Status(
        PaymentStatusRequest request, [FromHeader(Name = "X-Api-Key")] string? apiKey)
    {
        if (apiKey == null || !ApiKeyHasher.Matches(apiKey, config["Psp:CallbackKeyHash"] ?? ""))
        {
            return Unauthorized("Wrong API key.");
        }

        var result = await paymentStatusService.HandleAsync(request);
        if (result == PaymentStatusResult.OrderNotFound)
        {
            return NotFound("Order not found.");
        }
        return Ok();
    }
}
