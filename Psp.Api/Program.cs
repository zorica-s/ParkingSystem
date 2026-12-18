using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Psp.Api.Plugins;
using Psp.Api.Repositories;
using Psp.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PspDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PspDb")));

// Used to encrypt the clients' callback keys in the database.
builder.Services.AddDataProtection();

// Repositories
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// Services
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<IPaymentResultService, PaymentResultService>();

// Payment methods as plug-ins. A new method = a new class + a row in the PaymentMethods table.
builder.Services.AddScoped<IPaymentPlugin, CardPlugin>();
builder.Services.AddScoped<IPaymentPlugin, QrPlugin>();

// Background job that asks the bank for the final status of PENDING transactions (QR payment).
builder.Services.AddHostedService<StatusCheckJob>();

// Client for sending the payment status to the clients (their StatusUrl).
builder.Services.AddHttpClient<IClientNotifier, ClientNotifier>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Client for calling the bank over HTTPS.
builder.Services.AddHttpClient<IBankClient, BankClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Bank:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Register the clients from configuration (e.g. the parking system).
using (var scope = app.Services.CreateScope())
{
    var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("ClientCallbackKey");
    ClientSeeder.Seed(scope.ServiceProvider.GetRequiredService<PspDbContext>(), app.Configuration, protector);
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
