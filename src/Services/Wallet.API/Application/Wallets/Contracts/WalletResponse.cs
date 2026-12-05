using Wallet.API.Domain.Enums;

namespace Wallet.API.Application.Wallets.Contracts;

public sealed record WalletResponse(
    Guid Id,
    Guid UserId,
    string Currency,
    WalletStatus Status,
    decimal AvailableBalance,
    decimal HeldBalance,
    DateTime CreatedAt);
