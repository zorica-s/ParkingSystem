using System.Net;
using Psp.Api.Services;

namespace Psp.Api.Pages;

// HTML of the checkout page, where the user chooses the payment method.
// A plain HTML page is enough here, the PSP doesn't need its own React app.
public static class CheckoutPage
{
    public static string Render(CheckoutView view)
    {
        string content;

        if (view.Status != "CREATED")
        {
            content = "<p>This payment has already been started. Please go back to the shop.</p>";
        }
        else
        {
            var buttons = string.Join("", view.PaymentMethods.Select(m => $"""
                <form method="post" action="/checkout/{view.TransactionId}/method">
                  <input type="hidden" name="method" value="{WebUtility.HtmlEncode(m.Code)}">
                  <button type="submit">{WebUtility.HtmlEncode(m.Name)}</button>
                </form>
                """));

            content = $"""
                <p>Choose how you want to pay:</p>
                {buttons}
                """;
        }

        return Layout($"""
            <p class="muted">Payment for {WebUtility.HtmlEncode(view.ClientName)}</p>
            <p class="price">{view.Amount:0.00} {WebUtility.HtmlEncode(view.Currency)}</p>
            {content}
            """);
    }

    public static string NotFound()
    {
        return Message("Payment not found.");
    }

    public static string Message(string message)
    {
        return Layout($"<p>{WebUtility.HtmlEncode(message)}</p>");
    }

    private static string Layout(string body)
    {
        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>PSP - Checkout</title>
              <style>
                body { margin: 0; font-family: Arial, Helvetica, sans-serif; background: #f2f4f7; color: #222; }
                header { padding: 12px 24px; background: #2e7d32; color: white; font-weight: bold; font-size: 20px; }
                main { max-width: 420px; margin: 40px auto; padding: 24px; background: white; border-radius: 8px; box-shadow: 0 1px 4px rgba(0,0,0,0.1); }
                .price { font-size: 28px; font-weight: bold; margin: 8px 0 20px; }
                .muted { color: #666; margin: 0; }
                form { margin-bottom: 10px; }
                button { width: 100%; padding: 12px; border: none; border-radius: 4px; background: #2e7d32; color: white; font-size: 16px; cursor: pointer; }
              </style>
            </head>
            <body>
              <header>Payment Service Provider</header>
              <main>{{body}}</main>
            </body>
            </html>
            """;
    }
}
