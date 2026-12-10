using Microsoft.AspNetCore.Mvc;
using Psp.Api.Pages;
using Psp.Api.Services;

namespace Psp.Api.Controllers;

// Pages that the user sees in the browser (not an API for other services).
[Route("checkout")]
public class CheckoutController : Controller
{
    private readonly ICheckoutService checkoutService;

    public CheckoutController(ICheckoutService checkoutService)
    {
        this.checkoutService = checkoutService;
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
