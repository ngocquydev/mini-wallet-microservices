using Scalar.AspNetCore;
using Shared.Observability;
using Microsoft.EntityFrameworkCore;
using Wallet.API.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddSharedObservability("Wallet.API");
builder.Services.AddOpenApi();
builder.Services.AddDbContext<WalletDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("WalletDb")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:WalletDb configuration.")));

var app = builder.Build();

app.UseSharedObservability();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // Giao diện test API tại /scalar/v1
}

app.MapGet("/health", (ILogger<Program> logger) =>
{
    logger.LogInformation("Wallet.API xử lý yêu cầu từ Gateway thành công");
    return Results.Ok(new
    {
        Service = "Wallet.API",
        Message = "Hello Microservices!",
        Timestamp = DateTime.UtcNow
    });
});

app.Run();
