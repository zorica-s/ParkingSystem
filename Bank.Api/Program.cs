using System.Text;
using Bank.Api.Data;
using Bank.Api.Repositories;
using Bank.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BankDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("BankDb")));

// Repositories
builder.Services.AddScoped<IMerchantRepository, MerchantRepository>();
builder.Services.AddScoped<IPaymentRequestRepository, PaymentRequestRepository>();
builder.Services.AddScoped<ICardRepository, CardRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();

// Services
builder.Services.AddSingleton<ICardSecurityService, CardSecurityService>();
builder.Services.AddScoped<IPaymentRequestService, PaymentRequestService>();
builder.Services.AddScoped<ICardPaymentService, CardPaymentService>();
builder.Services.AddScoped<IMobileService, MobileService>();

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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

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

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Test accounts and cards (only in development).
    using var scope = app.Services.CreateScope();
    TestDataSeeder.Seed(
        scope.ServiceProvider.GetRequiredService<BankDbContext>(),
        scope.ServiceProvider.GetRequiredService<ICardSecurityService>(),
        app.Logger);
}

// Register the merchants from configuration (e.g. the parking system).
using (var scope = app.Services.CreateScope())
{
    MerchantSeeder.Seed(scope.ServiceProvider.GetRequiredService<BankDbContext>(), app.Configuration);
}

app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    app.UseCors("MobileWeb");
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
