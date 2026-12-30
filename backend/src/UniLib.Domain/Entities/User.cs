using UniLib.Domain.Common;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;
using UniLib.Domain.ValueObjects;

namespace UniLib.Domain.Entities;

/// <summary>
/// Gốc của cây kế thừa User → Reader, Staff → Librarian / Admin.
/// Lưu chung bảng users theo kiểu TPH, cột phân biệt là user_type.
/// </summary>
public abstract class User : BaseEntity
{
    public string Email { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;

    public void ChangePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new BusinessRuleException("BR-01", "Mật khẩu mã hóa không được để trống.");
        PasswordHash = newPasswordHash;
    }

    public void Deactivate() => AccountStatus = AccountStatus.Disabled;

    public void Activate() => AccountStatus = AccountStatus.Active;
}

/// <summary>Bạn đọc. Mượn sách bằng thẻ QR (LibraryCard).</summary>
public class Reader : User
{
    /// <summary>Mã SV/GV, không trùng (BR-02).</summary>
    public string ReaderCode { get; set; } = null!;
    public string? Phone { get; set; }
    public string? PhotoUrl { get; set; }

    public ICollection<LibraryCard> Cards { get; set; } = new List<LibraryCard>();
    public ICollection<LoanRequest> LoanRequests { get; set; } = new List<LoanRequest>();
    public ICollection<Fine> Fines { get; set; } = new List<Fine>();

    /// <summary>Thẻ hiệu lực hiện tại (chưa bị hủy vĩnh viễn) — BR-40.</summary>
    public LibraryCard? CurrentCard => Cards.FirstOrDefault(c => c.Status != CardStatus.Revoked);

    /// <summary>
    /// Kiểm tra bạn đọc có được mượn thêm <paramref name="newCount"/> cuốn không (đề bài R4).
    /// Thứ tự: thẻ hợp lệ (BR-43) → không có sách quá hạn (BR-22) → không nợ phạt (BR-22)
    /// → đang giữ + số cuốn mới ≤ hạn mức (BR-21).
    /// Số liệu (đang giữ, có quá hạn, có nợ phạt) do handler truy vấn CSDL rồi truyền vào,
    /// để hàm này không phụ thuộc EF Core và unit test được.
    /// </summary>
    /// <param name="card">Thẻ vừa quét ở quầy.</param>
    /// <param name="holding">Số cuốn đang giữ = đang mượn + đang giữ chỗ chờ nhận.</param>
    /// <param name="newCount">Số cuốn muốn mượn thêm lần này.</param>
    /// <param name="maxBooks">Hạn mức, lấy từ system_configs (MaxBooksPerReader = 5).</param>
    public BorrowCheck CanBorrow(LibraryCard? card, int holding, int newCount, bool hasOverdue,
        bool hasUnpaidFine, DateOnly today, int maxBooks = 5)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(holding);
        ArgumentOutOfRangeException.ThrowIfLessThan(newCount, 1);

        if (card is null || card.ReaderId != Id || !card.IsUsable(today))
            return BorrowCheck.Fail("BR-43", "Thẻ không hợp lệ, đã hết hạn hoặc đang bị khóa.");
        if (AccountStatus != AccountStatus.Active)
            return BorrowCheck.Fail("BR-43", "Tài khoản bạn đọc đang bị khóa.");
        if (hasOverdue)
            return BorrowCheck.Fail("BR-22", "Bạn đọc đang có sách quá hạn chưa trả.");
        if (hasUnpaidFine)
            return BorrowCheck.Fail("BR-22", "Bạn đọc còn tiền phạt chưa nộp.");
        if (holding + newCount > maxBooks)
            return BorrowCheck.Fail("BR-21",
                $"Chỉ được giữ tối đa {maxBooks} cuốn (đang giữ {holding}, thêm {newCount}).");

        return BorrowCheck.Ok();
    }
}

/// <summary>Nhân viên thư viện.</summary>
public abstract class Staff : User
{
    public string StaffCode { get; set; } = null!;
}

/// <summary>Thủ thư: quản lý bản sao, mượn trả tại quầy, quản lý thẻ.</summary>
public class Librarian : Staff
{
}

/// <summary>Quản trị viên: tạo tài khoản thủ thư, cấu hình hệ thống (BR-01).</summary>
public class Admin : Staff
{
}
