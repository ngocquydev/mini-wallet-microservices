using Wallet.API.Domain.Enums;

namespace Wallet.API.Domain.Entities;

public class LedgerEntry
{
    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public EntryType Type { get; private set; }
    public decimal Amount { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public Guid ReferenceId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private LedgerEntry() { }

    internal static LedgerEntry Create(
        Guid walletId,
        EntryType type,
        decimal amount,
        decimal balanceAfter,
        Guid referenceId,
        string description) => new()
        {
            Id = Guid.NewGuid(),
            WalletId = walletId,
            Type = type,
            Amount = amount,
            BalanceAfter = balanceAfter,
            ReferenceId = referenceId,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };
}