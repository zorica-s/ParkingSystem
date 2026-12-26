namespace Bank.Api.Security;

// Headers that protect the card page in the browser. Added to every response of the bank.
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        // The browser doesn't save the page, so the card data can't be seen with the Back button.
        headers.CacheControl = "no-store";

        // No scripts, the form can be sent only to the bank, and the page can't be shown
        // inside another site (clickjacking).
        headers.ContentSecurityPolicy =
            "default-src 'none'; style-src 'unsafe-inline'; img-src data:; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";

        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        return next(context);
    }
}
