using Wallet.API.Application.Wallets.Contracts;
using Wallet.API.Application.Abstractions;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Wallet.API.Application.Wallets;

public sealed class WalletService(IWalletCreationStore creationStore, IWalletRepository repository) : IWalletService
{
    public Task<WalletResponse> CreateAsync(CreateWalletRequest request, string idempotencyKey, CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty)
            throw new WalletRequestException(400, "UserId must not be empty.");
        var currency = request.Currency?.Trim().ToUpperInvariant();
        if (currency is null || currency.Length != 3 || currency.Any(c => c < 'A' || c > 'Z'))
            throw new WalletRequestException(400, "Currency must contain three letters, for example VND.");
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128 ||
            idempotencyKey.Any(c => c < '!' || c > '~'))
            throw new WalletRequestException(400, "Idempotency-Key must contain 1 to 128 printable ASCII characters without spaces.");
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new { request.UserId, Currency = currency }))));
        return creationStore.CreateAsync(request.UserId, currency, idempotencyKey, hash, cancellationToken);
    }

    public async Task<WalletResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(id, cancellationToken);
        return wallet is null ? null : new WalletResponse(wallet.Id, wallet.UserId, wallet.Currency,
            wallet.Status, wallet.AvailableBalance, wallet.HeldBalance, wallet.CreatedAt);
    }
}
