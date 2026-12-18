using System.Net;
using Bank.Api.Services;
using QRCoder;

namespace Bank.Api.Pages;

// HTML of the bank payment page (PAYMENT_URL), where the user enters the card data.
// The amount is shown as text, not as a form field, so it can't be changed.
public static class PaymentPage
{
    // Logos of the accepted cards (spec: the form must show the cards the bank accepts).
    private const string CardLogos = """
        <div class="logos">
          <svg width="56" height="34" viewBox="0 0 56 34"><rect width="56" height="34" rx="4" fill="#1a1f71"/><text x="28" y="22" font-family="Arial" font-size="14" font-weight="bold" font-style="italic" fill="white" text-anchor="middle">VISA</text></svg>
          <svg width="56" height="34" viewBox="0 0 56 34"><rect width="56" height="34" rx="4" fill="#222"/><circle cx="22" cy="17" r="10" fill="#eb001b"/><circle cx="34" cy="17" r="10" fill="#f79e1b" fill-opacity="0.9"/></svg>
          <svg width="56" height="34" viewBox="0 0 56 34"><rect width="56" height="34" rx="4" fill="#00539f"/><text x="28" y="21" font-family="Arial" font-size="10" font-weight="bold" fill="white" text-anchor="middle">DinaCard</text></svg>
        </div>
        """;

    public static string Form(PaymentPageView view, List<string>? errors = null, CardForm? previous = null)
    {
        var errorHtml = errors == null || errors.Count == 0
            ? ""
            : "<div class=\"error\">" + string.Join("<br>", errors.Select(WebUtility.HtmlEncode)) + "</div>";

        // Only the name and expiry date are kept after a wrong input. Card number and CVV are typed again.
        var holder = WebUtility.HtmlEncode(previous?.HolderName ?? "");
        var expiry = WebUtility.HtmlEncode(previous?.Expiry ?? "");

        return Layout($"""
            {Header(view)}
            {CardLogos}
            <form method="post" action="/pay/{view.PaymentId}" autocomplete="off">
              <label>Card number
                <input name="cardNumber" inputmode="numeric" placeholder="4111 1111 1111 1111" maxlength="23" required>
              </label>
              <label>Card holder
                <input name="holderName" value="{holder}" placeholder="MARKO MARKOVIC" required>
              </label>
              <div class="row">
                <label>Expiry (MM/YY)
                  <input name="expiry" value="{expiry}" placeholder="12/28" maxlength="5" required>
                </label>
                <label>CVV
                  <input name="cvv" type="password" inputmode="numeric" maxlength="3" required>
                </label>
              </div>
              {errorHtml}
              <button type="submit">Pay {view.Amount:0.00} {WebUtility.HtmlEncode(view.Currency)}</button>
            </form>
            """);
    }

    // QR payment: the IPS QR code that the user scans with the bank mobile app.
    // The page reloads every 3 seconds to see if the payment was made.
    public static string Qr(PaymentPageView view)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(view.QrText!, QRCodeGenerator.ECCLevel.M, forceUtf8: true);
        var png = Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(6));

        // IPS works only in RSD, so a different currency is shown with the exchange rate.
        var conversion = view.Currency == "RSD" ? "" : $"""
            <p class="muted">= {view.AmountRsd:0.00} RSD (exchange rate {view.ExchangeRate:0.0000})</p>
            """;

        return Layout($"""
            <meta http-equiv="refresh" content="3">
            {Header(view)}
            {conversion}
            <img class="qr" src="data:image/png;base64,{png}" alt="IPS QR code">
            <p>Scan the QR code with the bank mobile app and confirm the payment.</p>
            <p class="muted">Valid until {view.ExpiresAt.ToLocalTime():HH:mm}. This page refreshes by itself.</p>
            <details><summary class="muted">QR code text</summary><code>{WebUtility.HtmlEncode(view.QrText)}</code></details>
            """);
    }

    // returnUrl: link back to the shop (through the PSP). The page also goes there by itself after 3 seconds.
    public static string Message(PaymentPageView? view, string message, bool success, string? returnUrl = null)
    {
        var header = view == null ? "" : Header(view);
        var css = success ? "success" : "error";
        var back = returnUrl == null ? "" : $"""
            <meta http-equiv="refresh" content="3;url={WebUtility.HtmlEncode(returnUrl)}">
            <p class="muted">You will be returned to the shop in a few seconds.</p>
            <a class="button" href="{WebUtility.HtmlEncode(returnUrl)}">Back to the shop</a>
            """;

        return Layout($"""
            {header}
            <div class="{css}">{WebUtility.HtmlEncode(message)}</div>
            {back}
            """);
    }

    private static string Header(PaymentPageView view)
    {
        return $"""
            <p class="muted">Payment to {WebUtility.HtmlEncode(view.MerchantName)}</p>
            <p class="price">{view.Amount:0.00} {WebUtility.HtmlEncode(view.Currency)}</p>
            """;
    }

    private static string Layout(string body)
    {
        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>Bank - Payment</title>
              <style>
                * { box-sizing: border-box; }
                body { margin: 0; font-family: Arial, Helvetica, sans-serif; background: #f2f4f7; color: #222; }
                header { padding: 12px 24px; background: #6a1b9a; color: white; font-weight: bold; font-size: 20px; }
                main { max-width: 420px; margin: 40px auto; padding: 24px; background: white; border-radius: 8px; box-shadow: 0 1px 4px rgba(0,0,0,0.1); }
                .price { font-size: 28px; font-weight: bold; margin: 8px 0 16px; }
                .muted { color: #666; margin: 0; }
                .logos { display: flex; gap: 8px; margin-bottom: 16px; }
                label { display: block; margin-bottom: 14px; font-size: 14px; }
                input { display: block; width: 100%; margin-top: 4px; padding: 8px; border: 1px solid #ccc; border-radius: 4px; font-size: 15px; }
                .row { display: flex; gap: 12px; }
                .row label { flex: 1; }
                button { width: 100%; padding: 12px; border: none; border-radius: 4px; background: #6a1b9a; color: white; font-size: 16px; cursor: pointer; }
                .error { color: #c62828; margin: 8px 0 16px; font-size: 14px; }
                .success { color: #2e7d32; font-weight: bold; margin: 8px 0; }
                .qr { display: block; width: 260px; height: 260px; margin: 8px auto 16px; }
                code { display: block; margin-top: 6px; font-size: 12px; word-break: break-all; }
                .button { display: block; margin-top: 16px; padding: 12px; border-radius: 4px; background: #6a1b9a; color: white; text-align: center; text-decoration: none; }
              </style>
            </head>
            <body>
              <header>Bank</header>
              <main>{{body}}</main>
            </body>
            </html>
            """;
    }
}
