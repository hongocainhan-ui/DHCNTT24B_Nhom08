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
    /// Kiểm tra điều kiện mượn sách tại quầy/trực tuyến (BR-21, BR-22, BR-43).
    /// </summary>
    public BorrowCheck CanBorrow(
        int holding,
        int newCount,
        bool hasOverdue,
        bool hasUnpaidFine,
        DateOnly today,
        int maxBooks = 5)
    {
        var card = CurrentCard;
        if (card is null)
            return BorrowCheck.Fail("BR-43", "Bạn đọc chưa được cấp thẻ thư viện.");

        if (!card.IsUsable(today))
            return BorrowCheck.Fail("BR-43", "Thẻ không hợp lệ, đã bị khóa hoặc đã hết hạn.");

        if (hasOverdue)
            return BorrowCheck.Fail("BR-22", "Bạn đọc đang có sách quá hạn chưa trả.");

        if (hasUnpaidFine)
            return BorrowCheck.Fail("BR-22", "Bạn đọc còn tiền phạt chưa nộp.");

        if (newCount <= 0)
            return BorrowCheck.Fail("BR-20", "Phải chọn ít nhất 1 cuốn sách để mượn.");

        if (holding + newCount > maxBooks)
            return BorrowCheck.Fail("BR-21", $"Chỉ được giữ tối đa {maxBooks} cuốn (đang giữ {holding}, thêm {newCount}).");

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
