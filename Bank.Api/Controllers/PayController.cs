using Bank.Api.Pages;
using Bank.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bank.Api.Controllers;

// The bank payment page that the user sees (PAYMENT_URL). Not an API for other services.
[Route("pay")]
[AllowAnonymous] // the buyer pays with card data, without a bank login
public class PayController : Controller
{
    private readonly ICardPaymentService cardPaymentService;
    private readonly IConfiguration config;

    public PayController(ICardPaymentService cardPaymentService, IConfiguration config)
    {
        this.cardPaymentService = cardPaymentService;
        this.config = config;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Show(Guid id)
    {
        var view = await cardPaymentService.GetPageAsync(id);
        if (view == null)
        {
            return Html(PaymentPage.Message(null, "Payment not found.", false));
        }
        if (view.Type == "QR")
        {
            return ShowQr(view);
        }
        if (view.ClosedMessage != null)
        {
            return Html(PaymentPage.Message(view, view.ClosedMessage, false, ReturnUrl(id)));
        }
        return Html(PaymentPage.Form(view));
    }

    // QR payment: the page shows the QR code and reloads itself every few seconds.
    // When the payment is made in the mobile app, it shows the result and goes back to the shop.
    private ContentResult ShowQr(PaymentPageView view)
    {
        return view.Status switch
        {
            "SUCCESS" => Html(PaymentPage.Message(view, "Payment successful.", true, ReturnUrl(view.PaymentId))),
            "FAILED" => Html(PaymentPage.Message(view, "Payment failed.", false, ReturnUrl(view.PaymentId))),
            _ when view.ClosedMessage != null => Html(PaymentPage.Message(view, view.ClosedMessage, false, ReturnUrl(view.PaymentId))),
            _ => Html(PaymentPage.Qr(view))
        };
    }

    [HttpPost("{id}")]
    public async Task<IActionResult> Pay(Guid id, [FromForm] CardForm form)
    {
        var result = await cardPaymentService.PayAsync(id, form);

        return result.Outcome switch
        {
            CardPaymentOutcome.NotFound => Html(PaymentPage.Message(null, "Payment not found.", false)),
            CardPaymentOutcome.InvalidForm => Html(PaymentPage.Form(result.Page!, result.Errors, form)),
            CardPaymentOutcome.Success => Html(PaymentPage.Message(result.Page, result.Message, true, ReturnUrl(id))),
            _ => Html(PaymentPage.Message(result.Page, result.Message, false, ReturnUrl(id)))
        };
    }

    // The user goes back to the shop through the PSP, which knows the shop's SUCCESS/FAILED/ERROR pages.
    private string ReturnUrl(Guid paymentId)
    {
        return $"{config["Psp:BaseUrl"]}/checkout/return/{paymentId}";
    }

    private ContentResult Html(string html)
    {
        return Content(html, "text/html");
    }
}
