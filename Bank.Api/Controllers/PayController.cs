using Bank.Api.Pages;
using Bank.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Bank.Api.Controllers;

// The bank payment page that the user sees (PAYMENT_URL). Not an API for other services.
[Route("pay")]
public class PayController : Controller
{
    private readonly ICardPaymentService cardPaymentService;

    public PayController(ICardPaymentService cardPaymentService)
    {
        this.cardPaymentService = cardPaymentService;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Show(Guid id)
    {
        var view = await cardPaymentService.GetPageAsync(id);
        if (view == null)
        {
            return Html(PaymentPage.Message(null, "Payment not found.", false));
        }
        if (view.ClosedMessage != null)
        {
            return Html(PaymentPage.Message(view, view.ClosedMessage, false));
        }
        return Html(PaymentPage.Form(view));
    }

    [HttpPost("{id}")]
    public async Task<IActionResult> Pay(Guid id, [FromForm] CardForm form)
    {
        var result = await cardPaymentService.PayAsync(id, form);

        return result.Outcome switch
        {
            CardPaymentOutcome.NotFound => Html(PaymentPage.Message(null, "Payment not found.", false)),
            CardPaymentOutcome.InvalidForm => Html(PaymentPage.Form(result.Page!, result.Errors, form)),
            CardPaymentOutcome.Success => Html(PaymentPage.Message(result.Page, result.Message, true)),
            _ => Html(PaymentPage.Message(result.Page, result.Message, false))
        };
    }

    private ContentResult Html(string html)
    {
        return Content(html, "text/html");
    }
}
