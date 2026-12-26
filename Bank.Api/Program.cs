using System.Security.Authentication;
using System.Text;
using System.Threading.RateLimiting;
using Bank.Api.Data;
using Bank.Api.Repositories;
using Bank.Api.Security;
using Bank.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// PCI DSS requirement 4: only TLS 1.2 and 1.3.
builder.WebHost.ConfigureKestrel(options =>
    options.ConfigureHttpsDefaults(https => https.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13));

builder.Services.AddDbContext<BankDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("BankDb")));

// Repositories
builder.Services.AddScoped<IMerchantRepository, MerchantRepository>();
builder.Services.AddScoped<IPaymentRequestRepository, PaymentRequestRepository>();
builder.Services.AddScoped<ICardRepository, CardRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// Services
builder.Services.AddSingleton<ICardSecurityService, CardSecurityService>();
builder.Services.AddScoped<IPaymentRequestService, PaymentRequestService>();
builder.Services.AddScoped<ICardPaymentService, CardPaymentService>();
builder.Services.AddScoped<IMobileService, MobileService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();

// Login for the bank mobile app (JWT). The key is in user secrets (see scripts/setup-secrets.ps1).
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is missing. Run scripts/setup-secrets.ps1 (see README.md).");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            // The login is valid exactly Jwt:ExpiresMinutes (by default 5 more minutes are allowed).
            ClockSkew = TimeSpan.Zero
        };
    });

// PCI DSS requirement 7: everything needs a login, except the controllers marked with [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Client for sending payment results to the PSP over HTTPS.
builder.Services.AddHttpClient<IPspNotifier, PspNotifier>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Psp:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Client for the exchange rate service (QR payment: conversion to RSD).
builder.Services.AddHttpClient<IExchangeRateService, ExchangeRateService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExchangeRates:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

// Development only: the bank mobile app can also run in the browser (Expo web, http://localhost:8081)
// for testing without a phone. A browser allows such calls only if the bank allows that address (CORS).
// The app on the phone doesn't need this.
builder.Services.AddCors(options =>
    options.AddPolicy("MobileWeb", policy =>
        policy.WithOrigins("http://localhost:8081").AllowAnyHeader().AllowAnyMethod()));

// Rate limiting: protects the login from guessing passwords.
// Too many requests from one IP address in a minute get 429. The limits are in appsettings.json.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
        await context.HttpContext.Response.WriteAsync("Too many requests. Please wait a minute and try again.", token);

    options.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue<int>("RateLimit:LoginPerMinute"),
            Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    // Test accounts and cards (only in development).
    using var scope = app.Services.CreateScope();
    TestDataSeeder.Seed(
        scope.ServiceProvider.GetRequiredService<BankDbContext>(),
        scope.ServiceProvider.GetRequiredService<ICardSecurityService>(),
        app.Logger);

    // Test cards for the performance test (see performance/run-test.ps1).
    var cardsFile = app.Configuration["PerformanceTest:CardsFile"];
    if (!string.IsNullOrEmpty(cardsFile))
    {
        PerformanceDataSeeder.Seed(
            scope.ServiceProvider.GetRequiredService<BankDbContext>(),
            scope.ServiceProvider.GetRequiredService<ICardSecurityService>(),
            cardsFile);
    }
}

// Register the merchants from configuration (e.g. the parking system).
using (var scope = app.Services.CreateScope())
{
    MerchantSeeder.Seed(scope.ServiceProvider.GetRequiredService<BankDbContext>(), app.Configuration);
}

app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseCors("MobileWeb");
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
