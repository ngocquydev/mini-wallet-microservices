using WalletEntity = Wallet.API.Domain.Entities.Wallet;

namespace Wallet.API.Application.Abstractions;

public interface IWalletRepository
{
    Task<WalletEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task AddAsync(WalletEntity wallet, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
