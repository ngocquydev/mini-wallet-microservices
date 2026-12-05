using Shared.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.AddSharedObservability("Wallet.API");

var app = builder.Build();

app.UseSharedObservability();

app.MapGet("/hello", (ILogger<Program> logger) =>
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