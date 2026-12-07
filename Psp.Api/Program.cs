using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PspDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PspDb")));

// Repositories and services are registered here as they are added.

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
