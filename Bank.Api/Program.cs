using Bank.Api.Data;
using Bank.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BankDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("BankDb")));

// Services
builder.Services.AddSingleton<ICardSecurityService, CardSecurityService>();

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
