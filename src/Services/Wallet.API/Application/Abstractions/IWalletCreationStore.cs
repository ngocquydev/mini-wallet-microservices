using Wallet.API.Application.Wallets.Contracts;

namespace Wallet.API.Application.Abstractions;

public interface IWalletCreationStore
{
    Task<WalletResponse> CreateAsync(Guid userId, string currency, string key, string requestHash,
        CancellationToken cancellationToken);
}
