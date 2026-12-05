using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.API.Application.Abstractions;
using Wallet.API.Application.Wallets;
using Wallet.API.Application.Wallets.Contracts;

namespace Wallet.API.Infrastructure.Persistence.Repositories;

public sealed class WalletCreationStore(IDbContextFactory<WalletDbContext> factory) : IWalletCreationStore
{
    public async Task<WalletResponse> CreateAsync(Guid userId, string currency, string key,
        string requestHash, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var previous = await FindAsync(db, key, cancellationToken);
        if (previous is not null) return Replay(previous, requestHash);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var wallet = Domain.Entities.Wallet.Create(userId, currency);
            var response = new WalletResponse(wallet.Id, wallet.UserId, wallet.Currency, wallet.Status,
                wallet.AvailableBalance, wallet.HeldBalance, wallet.CreatedAt);
            db.Wallets.Add(wallet);
            db.Set<WalletCreationRecord>().Add(new WalletCreationRecord
            {
                Key = key,
                RequestHash = requestHash,
                WalletId = wallet.Id,
                ResponseJson = JsonSerializer.Serialize(response),
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return response;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "PK_wallet_creation_requests" or "IX_wallets_UserId"
        })
        {
            await transaction.RollbackAsync(cancellationToken);
            // The failed context is discarded; read the winning committed transaction afresh.
            await using var readDb = await factory.CreateDbContextAsync(cancellationToken);
            var winner = await FindAsync(readDb, key, cancellationToken);
            if (winner is not null) return Replay(winner, requestHash);
            throw new WalletRequestException(409, "User already has a wallet.");
        }
    }

    private static Task<WalletCreationRecord?> FindAsync(WalletDbContext db, string key, CancellationToken ct) =>
        db.Set<WalletCreationRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Scope == "CreateWallet" && x.Key == key, ct);

    private static WalletResponse Replay(WalletCreationRecord record, string hash)
    {
        if (record.RequestHash != hash)
            throw new WalletRequestException(409, "Idempotency-Key was already used for a different request.");
        return JsonSerializer.Deserialize<WalletResponse>(record.ResponseJson)
            ?? throw new InvalidOperationException("Invalid stored wallet response.");
    }
}
