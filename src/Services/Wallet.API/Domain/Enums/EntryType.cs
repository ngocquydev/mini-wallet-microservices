namespace Wallet.API.Domain.Enums;

public enum EntryType
{
    Credit = 1,  // Cộng tiền khả dụng (Nạp / Nhận chuyển khoản)
    Debit = 2,   // Trừ tiền chính thức (Hoàn tất thanh toán)
    Hold = 3,    // Tạm giữ tiền khi giao dịch đang xử lý
    Release = 4  // Hoàn trả tiền tạm giữ nếu giao dịch lỗi
}