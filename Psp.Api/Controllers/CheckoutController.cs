using Microsoft.AspNetCore.Mvc;
using Psp.Api.Pages;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

// Pages that the user sees in the browser (not an API for other services).
[Route("checkout")]
public class CheckoutController : Controller
{
    private readonly ICheckoutService checkoutService;
    private readonly IPaymentResultService paymentResultService;

    public CheckoutController(ICheckoutService checkoutService, IPaymentResultService paymentResultService)
    {
        this.checkoutService = checkoutService;
        this.paymentResultService = paymentResultService;
    }

    // After paying on the bank page, the user comes back here and the PSP sends them
    // to the client's SUCCESS_URL, FAILED_URL or ERROR_URL.
    [HttpGet("return/{paymentId}")]
    public async Task<IActionResult> Return(Guid paymentId)
    {
        var url = await paymentResultService.GetReturnUrlAsync(paymentId);
        if (url == null)
        {
            return Content(CheckoutPage.NotFound(), "text/html");
        }
        return Redirect(url);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Show(Guid id)
    {
        var view = await checkoutService.GetAsync(id);
        var html = view == null ? CheckoutPage.NotFound() : CheckoutPage.Render(view);
        return Content(html, "text/html");
    }

    // The user chose a payment method on the checkout page.
    [HttpPost("{id}/method")]
    public async Task<IActionResult> ChooseMethod(Guid id, [FromForm] string method)
    {
        var (redirectUrl, message) = await checkoutService.ChooseMethodAsync(id, method);
        if (redirectUrl != null)
        {
            return Redirect(redirectUrl);
        }
        return Content(CheckoutPage.Message(message!), "text/html");
    }
}
