using Scalar.AspNetCore;
using Shared.Observability;
using Microsoft.EntityFrameworkCore;
using Wallet.API.Infrastructure.Persistence;
using Wallet.API.Application.Abstractions;
using Wallet.API.Application.Wallets;
using Wallet.API.Endpoints;
using Wallet.API.Infrastructure.Persistence.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.AddSharedObservability("Wallet.API");
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "MiniWallet - Wallet API";
        document.Info.Version = "v1";
        document.Info.Description = "API tạo và tra cứu ví. Khi tạo ví, gửi Idempotency-Key để có thể gửi lại request an toàn.";
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        if (operation.Parameters is not null)
        {
            foreach (var parameter in operation.Parameters.OfType<Microsoft.OpenApi.OpenApiParameter>()
                         .Where(p => p.Name == "Idempotency-Key"))
            {
                parameter.Required = true;
                parameter.Description = "Bắt buộc: 1–128 ký tự ASCII hiển thị, không có khoảng trắng. " +
                    "Giữ nguyên key và body khi gửi lại; dùng key mới cho thao tác mới. " +
                    "Ví dụ: create-wallet-demo-001.";
            }
        }
        return Task.CompletedTask;
    });
});
builder.Services.AddScoped<IWalletRepository, WalletRepository>();
builder.Services.AddScoped<IWalletService, WalletService>();
builder.Services.AddScoped<IWalletCreationStore, WalletCreationStore>();
builder.Services.AddDbContextFactory<WalletDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("WalletDb")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:WalletDb configuration.")));

var app = builder.Build();

app.UseSharedObservability();
app.MapWalletEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("MiniWallet - Wallet API"));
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
