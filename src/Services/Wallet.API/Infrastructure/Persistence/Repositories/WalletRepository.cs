using Microsoft.EntityFrameworkCore;
using Wallet.API.Application.Abstractions;
using WalletEntity = Wallet.API.Domain.Entities.Wallet;

namespace Wallet.API.Infrastructure.Persistence.Repositories;

public sealed class WalletRepository(WalletDbContext db) : IWalletRepository
{
    public Task<WalletEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Wallets.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Wallets.AnyAsync(x => x.UserId == userId, cancellationToken);

    public async Task AddAsync(WalletEntity wallet, CancellationToken cancellationToken) =>
        await db.Wallets.AddAsync(wallet, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);
}
