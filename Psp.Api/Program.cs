using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PspDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PspDb")));

// Used to encrypt the clients' callback keys in the database.
builder.Services.AddDataProtection();

// Repositories and services are registered here as they are added.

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
