using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Wallet.API.Application.Wallets;
using Wallet.API.Application.Wallets.Contracts;
using Wallet.API.Infrastructure.Persistence;
using Wallet.API.Infrastructure.Persistence.Repositories;

namespace Wallet.Tests;

public sealed class WalletCreationTests
{
    [Fact]
    public async Task Concurrent_requests_are_atomic_and_idempotent()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WalletDbContext>()
            .UseNpgsql(postgres.GetConnectionString()).Options;
        var factory = new TestContextFactory(options);
        await using (var setup = factory.CreateDbContext())
            await setup.Database.MigrateAsync();

        async Task<WalletResponse> Create(CreateWalletRequest request, string key)
        {
            await using var db = factory.CreateDbContext();
            var service = new WalletService(new WalletCreationStore(factory), new WalletRepository(db));
            return await service.CreateAsync(request, key, CancellationToken.None);
        }

        var request = new CreateWalletRequest(Guid.NewGuid());
        var key = Guid.NewGuid().ToString();
        var results = await Task.WhenAll(Create(request, key), Create(request, key));
        Assert.Equal(results[0], results[1]);
        Assert.Equal(results[0], await Create(request, key));

        var mismatch = await Assert.ThrowsAsync<WalletRequestException>(() =>
            Create(new CreateWalletRequest(Guid.NewGuid()), key));
        Assert.Equal(409, mismatch.StatusCode);

        // A concurrent key collision must roll back the losing wallet insert too.
        var collisionKey = Guid.NewGuid().ToString();
        async Task<int> TryCreate(CreateWalletRequest input, string inputKey)
        {
            try { await Create(input, inputKey); return 201; }
            catch (WalletRequestException ex) { return ex.StatusCode; }
        }
        var collisions = await Task.WhenAll(
            TryCreate(new CreateWalletRequest(Guid.NewGuid()), collisionKey),
            TryCreate(new CreateWalletRequest(Guid.NewGuid()), collisionKey));
        Assert.Equal(new[] { 201, 409 }, collisions.Order().ToArray());

        var sameUser = new CreateWalletRequest(Guid.NewGuid());
        var duplicates = await Task.WhenAll(
            TryCreate(sameUser, Guid.NewGuid().ToString()),
            TryCreate(sameUser, Guid.NewGuid().ToString()));
        Assert.Equal(new[] { 201, 409 }, duplicates.Order().ToArray());

        await using var verification = factory.CreateDbContext();
        Assert.Equal(3, await verification.Wallets.CountAsync());
        Assert.Equal(3, await verification.Set<WalletCreationRecord>().CountAsync());
        Assert.Equal(1, await verification.Wallets.CountAsync(x => x.UserId == request.UserId));

        // Force the idempotency insert to fail after adding the wallet: neither may persist.
        await verification.Database.ExecuteSqlRawAsync(
            "ALTER TABLE wallet_creation_requests ADD CONSTRAINT test_reject_hash CHECK (\"RequestHash\" <> 'FAIL')");
        var failedUser = Guid.NewGuid();
        await Assert.ThrowsAsync<DbUpdateException>(() => new WalletCreationStore(factory)
            .CreateAsync(failedUser, "VND", Guid.NewGuid().ToString(), "FAIL", CancellationToken.None));
        Assert.False(await verification.Wallets.AnyAsync(x => x.UserId == failedUser));
        Assert.Equal(3, await verification.Set<WalletCreationRecord>().CountAsync());
    }

    private sealed class TestContextFactory(DbContextOptions<WalletDbContext> options)
        : IDbContextFactory<WalletDbContext>
    {
        public WalletDbContext CreateDbContext() => new(options);
    }
}

