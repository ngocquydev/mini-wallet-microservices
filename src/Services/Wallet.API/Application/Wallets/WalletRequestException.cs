namespace Wallet.API.Application.Wallets;

public sealed class WalletRequestException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
