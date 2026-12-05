namespace Wallet.API.Application.Wallets.Contracts;

public sealed record CreateWalletRequest(Guid UserId, string Currency = "VND");
