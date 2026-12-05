using Microsoft.AspNetCore.Mvc;
using Wallet.API.Application.Wallets;
using Wallet.API.Application.Wallets.Contracts;

namespace Wallet.API.Endpoints;

public static class WalletEndpoints
{
    public static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/wallets").WithTags("Wallets");
        group.MapPost("/", async (CreateWalletRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? key,
            IWalletService service, CancellationToken cancellationToken) =>
        {
            try
            {
                var response = await service.CreateAsync(request, key ?? string.Empty, cancellationToken);
                return Results.Created($"/wallets/{response.Id}", response);
            }
            catch (WalletRequestException ex)
            {
                return Results.Problem(ex.Message, statusCode: ex.StatusCode);
            }
        }).WithName("CreateWallet")
            .WithSummary("Tạo ví mới")
            .WithDescription("Gửi header Idempotency-Key và body gồm userId (UUID khác rỗng), currency " +
                "(3 chữ cái, mặc định VND; được trim và chuyển thành chữ hoa). " +
                "Ví dụ body: {\"userId\":\"9fca1492-6bb2-4840-b9d2-96ce8fc0e863\",\"currency\":\"VND\"}. " +
                "201: tạo ví hoặc trả lại kết quả ban đầu khi cùng key và nội dung. " +
                "400: input/key không hợp lệ. 409: user đã có ví hoặc key đã được dùng với nội dung khác. " +
                "Response có header Location trỏ đến GET /wallets/{id}.")
            .Produces<WalletResponse>(201).ProducesProblem(400).ProducesProblem(409);

        group.MapGet("/{id:guid}", async (Guid id, IWalletService service, CancellationToken cancellationToken) =>
        {
            var response = await service.GetByIdAsync(id, cancellationToken);
            return response is null ? Results.NotFound() : Results.Ok(response);
        }).WithName("GetWalletById")
            .WithSummary("Xem thông tin và số dư ví")
            .WithDescription("Dùng id ví từ response tạo ví. Trả 200 khi tìm thấy; 404 nếu ví không tồn tại.")
            .Produces<WalletResponse>().Produces(404);
        return app;
    }
}
