using Wallet.API.Application.Wallets.Contracts;

namespace Wallet.API.Application.Wallets;

public interface IWalletService
{
    Task<WalletResponse> CreateAsync(CreateWalletRequest request, string idempotencyKey, CancellationToken cancellationToken);
    Task<WalletResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
