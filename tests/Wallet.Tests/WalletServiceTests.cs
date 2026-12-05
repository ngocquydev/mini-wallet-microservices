using Wallet.API.Application.Abstractions;
using Wallet.API.Application.Wallets;
using Wallet.API.Application.Wallets.Contracts;
using Wallet.API.Domain.Enums;
using WalletEntity = Wallet.API.Domain.Entities.Wallet;

namespace Wallet.Tests;

public sealed class WalletServiceTests
{
    [Fact]
    public async Task Empty_user_is_rejected_before_storage()
    {
        var store = new CreationStoreStub();
        var service = new WalletService(store, new RepositoryStub());
        var error = await Assert.ThrowsAsync<WalletRequestException>(() =>
            service.CreateAsync(new(Guid.Empty), "key", default));
        Assert.Equal(400, error.StatusCode);
        Assert.Empty(store.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("VN")]
    [InlineData("VNDD")]
    [InlineData("V1D")]
    [InlineData("V D")]
    [InlineData("VĐD")]
    public async Task Invalid_currency_is_rejected_before_storage(string? currency)
    {
        var store = new CreationStoreStub();
        var service = new WalletService(store, new RepositoryStub());
        var error = await Assert.ThrowsAsync<WalletRequestException>(() =>
            service.CreateAsync(new(Guid.NewGuid(), currency!), "key", default));
        Assert.Equal(400, error.StatusCode);
        Assert.Empty(store.Calls);
    }

    public static IEnumerable<object?[]> InvalidKeys => new[]
    {
        new object?[] { null }, new object?[] { "" }, new object?[] { " " },
        new object?[] { "a b" }, new object?[] { " key" }, new object?[] { "key " },
        new object?[] { "key\t" }, new object?[] { "key\n" }, new object?[] { "khóa" },
        new object?[] { "key\u007f" }, new object?[] { new string('a', 129) }
    };

    [Theory]
    [MemberData(nameof(InvalidKeys))]
    public async Task Invalid_key_is_rejected_before_storage(string? key)
    {
        var store = new CreationStoreStub();
        var service = new WalletService(store, new RepositoryStub());
        var error = await Assert.ThrowsAsync<WalletRequestException>(() =>
            service.CreateAsync(new(Guid.NewGuid()), key!, default));
        Assert.Equal(400, error.StatusCode);
        Assert.Empty(store.Calls);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(128)]
    public async Task Valid_key_boundaries_and_normalized_currency_reach_storage(int length)
    {
        var store = new CreationStoreStub();
        var service = new WalletService(store, new RepositoryStub());
        var userId = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        var key = new string('a', length);
        var result = await service.CreateAsync(new(userId, " vnd "), key, cancellation.Token);
        var call = Assert.Single(store.Calls);
        Assert.Equal(userId, call.UserId);
        Assert.Equal("VND", call.Currency);
        Assert.Equal(key, call.Key);
        Assert.Equal(cancellation.Token, call.Token);
        Assert.Same(store.Response, result);
    }

    [Fact]
    public async Task Request_fingerprint_is_stable_for_equivalent_payloads_and_independent_of_key()
    {
        var store = new CreationStoreStub();
        var service = new WalletService(store, new RepositoryStub());
        var userId = Guid.NewGuid();
        await service.CreateAsync(new(userId, " vnd "), "key-1", default);
        await service.CreateAsync(new(userId, "VND"), "key-2", default);
        await service.CreateAsync(new(userId, "USD"), "key-1", default);
        await service.CreateAsync(new(Guid.NewGuid(), "VND"), "key-1", default);
        Assert.Equal(store.Calls[0].Hash, store.Calls[1].Hash);
        Assert.NotEqual(store.Calls[0].Hash, store.Calls[2].Hash);
        Assert.NotEqual(store.Calls[0].Hash, store.Calls[3].Hash);
    }

    [Fact]
    public async Task Conflict_from_storage_is_preserved()
    {
        var conflict = new WalletRequestException(409, "User already has a wallet.");
        var store = new CreationStoreStub { Failure = conflict };
        var service = new WalletService(store, new RepositoryStub());
        var error = await Assert.ThrowsAsync<WalletRequestException>(() =>
            service.CreateAsync(new(Guid.NewGuid()), "key", default));
        Assert.Same(conflict, error);
    }

    [Fact]
    public async Task Storage_failure_is_not_converted_to_success_or_validation_error()
    {
        var failure = new InvalidOperationException("Database unavailable");
        var service = new WalletService(new CreationStoreStub { Failure = failure }, new RepositoryStub());
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(new(Guid.NewGuid()), "key", default));
        Assert.Same(failure, error);
    }

    [Fact]
    public async Task Cancellation_from_storage_is_propagated()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var store = new CreationStoreStub { Failure = new OperationCanceledException(cancellation.Token) };
        var service = new WalletService(store, new RepositoryStub());
        var error = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.CreateAsync(new(Guid.NewGuid()), "key", cancellation.Token));
        Assert.Equal(cancellation.Token, error.CancellationToken);
    }

    [Fact]
    public async Task Missing_wallet_returns_null()
    {
        var repository = new RepositoryStub();
        var service = new WalletService(new CreationStoreStub(), repository);
        var id = Guid.NewGuid();
        using var cancellation = new CancellationTokenSource();
        Assert.Null(await service.GetByIdAsync(id, cancellation.Token));
        Assert.Equal(id, repository.RequestedId);
        Assert.Equal(cancellation.Token, repository.Token);
    }

    [Fact]
    public async Task Existing_wallet_returns_current_balances()
    {
        var wallet = WalletEntity.Create(Guid.NewGuid(), "USD");
        wallet.Deposit(100, Guid.NewGuid(), "Initial deposit");
        wallet.HoldFunds(25, Guid.NewGuid());
        var service = new WalletService(new CreationStoreStub(), new RepositoryStub { Wallet = wallet });
        var result = await service.GetByIdAsync(wallet.Id, default);
        Assert.Equal(new WalletResponse(wallet.Id, wallet.UserId, "USD", WalletStatus.Active,
            75, 25, wallet.CreatedAt), result);
    }

    private sealed record CreationCall(Guid UserId, string Currency, string Key, string Hash, CancellationToken Token);

    private sealed class CreationStoreStub : IWalletCreationStore
    {
        public List<CreationCall> Calls { get; } = [];
        public Exception? Failure { get; init; }
        public WalletResponse Response { get; } = new(Guid.NewGuid(), Guid.NewGuid(), "VND",
            WalletStatus.Active, 0, 0, DateTime.UtcNow);

        public Task<WalletResponse> CreateAsync(Guid userId, string currency, string key, string requestHash,
            CancellationToken cancellationToken)
        {
            Calls.Add(new(userId, currency, key, requestHash, cancellationToken));
            return Failure is null ? Task.FromResult(Response) : Task.FromException<WalletResponse>(Failure);
        }
    }

    private sealed class RepositoryStub : IWalletRepository
    {
        public WalletEntity? Wallet { get; init; }
        public Guid RequestedId { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<WalletEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            RequestedId = id;
            Token = cancellationToken;
            return Task.FromResult(Wallet);
        }

        public Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task AddAsync(WalletEntity wallet, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
