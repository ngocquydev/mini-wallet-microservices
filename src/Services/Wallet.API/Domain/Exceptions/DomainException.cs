namespace Wallet.API.Domain.Exceptions;

public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class InsufficientBalanceException(decimal available, decimal requested)
    : DomainException("INSUFFICIENT_BALANCE", $"Số dư khả dụng ({available:N0}) không đủ để thực hiện giao dịch ({requested:N0}).");

public sealed class InvalidAmountException(decimal amount)
    : DomainException("INVALID_AMOUNT", $"Số tiền giao dịch ({amount:N0}) phải lớn hơn 0.");

public sealed class InvalidHoldAmountException(decimal held, decimal requested)
    : DomainException("INVALID_HOLD_AMOUNT", $"Số dư tạm giữ ({held:N0}) không đủ để xử lý ({requested:N0}).");

public sealed class WalletInactiveException(Guid walletId)
    : DomainException("WALLET_INACTIVE", $"Ví {walletId} đang bị khóa hoặc ngừng hoạt động.");