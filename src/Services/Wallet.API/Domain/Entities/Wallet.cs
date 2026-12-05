using Wallet.API.Domain.Enums;
using Wallet.API.Domain.Exceptions;

namespace Wallet.API.Domain.Entities;

public class Wallet
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Currency { get; private set; } = "VND";
    public WalletStatus Status { get; private set; }
    public decimal AvailableBalance { get; private set; }
    public decimal HeldBalance { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public uint RowVersion { get; private set; }

    private readonly List<LedgerEntry> _ledgerEntries = [];
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    private Wallet() { }

    public static Wallet Create(Guid userId, string currency = "VND") => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Currency = currency,
        Status = WalletStatus.Active,
        AvailableBalance = 0,
        HeldBalance = 0,
        CreatedAt = DateTime.UtcNow
    };

    public void Deposit(decimal amount, Guid referenceId, string description)
    {
        EnsureActive();
        if (amount <= 0) throw new InvalidAmountException(amount);

        AvailableBalance += amount;
        _ledgerEntries.Add(LedgerEntry.Create(Id, EntryType.Credit, amount, AvailableBalance, referenceId, description));
    }

    public void HoldFunds(decimal amount, Guid transferId)
    {
        EnsureActive();
        if (amount <= 0) throw new InvalidAmountException(amount);
        if (AvailableBalance < amount) throw new InsufficientBalanceException(AvailableBalance, amount);

        AvailableBalance -= amount;
        HeldBalance += amount;
        _ledgerEntries.Add(LedgerEntry.Create(Id, EntryType.Hold, amount, AvailableBalance, transferId, "Tạm giữ tiền giao dịch"));
    }

    public void CommitHold(decimal amount, Guid transferId)
    {
        if (amount <= 0) throw new InvalidAmountException(amount);
        if (HeldBalance < amount) throw new InvalidHoldAmountException(HeldBalance, amount);

        HeldBalance -= amount;
        _ledgerEntries.Add(LedgerEntry.Create(Id, EntryType.Debit, amount, AvailableBalance, transferId, "Thanh toán giao dịch thành công"));
    }

    public void ReleaseHold(decimal amount, Guid transferId)
    {
        if (amount <= 0) throw new InvalidAmountException(amount);
        if (HeldBalance < amount) throw new InvalidHoldAmountException(HeldBalance, amount);

        HeldBalance -= amount;
        AvailableBalance += amount;
        _ledgerEntries.Add(LedgerEntry.Create(Id, EntryType.Release, amount, AvailableBalance, transferId, "Hoàn trả tiền tạm giữ"));
    }

    private void EnsureActive()
    {
        if (Status != WalletStatus.Active) throw new WalletInactiveException(Id);
    }
}