using UniLib.Domain.Common;
using UniLib.Domain.Enums;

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
