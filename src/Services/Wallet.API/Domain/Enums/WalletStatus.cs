namespace Wallet.API.Domain.Enums;

public enum WalletStatus
{
    Active = 1,
    Frozen = 2,  // Đóng băng ví khi phát hiện bất thường
    Closed = 3
}