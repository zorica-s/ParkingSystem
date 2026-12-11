using Bank.Api.Data;
using Bank.Api.Repositories;
using Bank.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BankDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("BankDb")));

// Repositories
builder.Services.AddScoped<IMerchantRepository, MerchantRepository>();
builder.Services.AddScoped<IPaymentRequestRepository, PaymentRequestRepository>();
builder.Services.AddScoped<ICardRepository, CardRepository>();

// Services
builder.Services.AddSingleton<ICardSecurityService, CardSecurityService>();
builder.Services.AddScoped<IPaymentRequestService, PaymentRequestService>();
builder.Services.AddScoped<ICardPaymentService, CardPaymentService>();

// Client for sending payment results to the PSP over HTTPS.
builder.Services.AddHttpClient<IPspNotifier, PspNotifier>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Psp:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(10);
});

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
app.MapControllers();

app.Run();
