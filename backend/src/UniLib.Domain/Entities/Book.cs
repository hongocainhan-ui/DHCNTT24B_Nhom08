using UniLib.Domain.Common;

namespace UniLib.Domain.Entities;

/// <summary>
/// Đầu sách (đề bài R3, BR-10, BR-11). Mỗi đầu sách có nhiều bản sao (BookCopy).
/// Các cột *Qty chỉ là cache — nguồn chuẩn là book_copies, cập nhật trong cùng transaction (BR-13).
/// </summary>
public class Book : BaseEntity
{
    /// <summary>Mã sách tự sinh, dạng TL-000123.</summary>
    public string Code { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Isbn { get; set; }

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public Guid? PublisherId { get; set; }
    public Publisher? Publisher { get; set; }

    public int? PublishYear { get; set; }
    public int? PageCount { get; set; }
    /// <summary>Giá bìa (VNĐ) — dùng tính bồi thường hư / mất (BR-32).</summary>
    public decimal CoverPrice { get; set; }
    public string? CoverUrl { get; set; }
    public string? Description { get; set; }

    public int TotalQty { get; set; }
    public int AvailableQty { get; set; }
    public int BorrowedQty { get; set; }
    public int WithdrawnQty { get; set; }
    /// <summary>Tổng số lượt mượn, dùng cho thống kê sách mượn nhiều.</summary>
    public int BorrowCount { get; set; }
    /// <summary>Không xóa cứng sách đã từng được mượn, chỉ ẩn (BR-14).</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<Author> Authors { get; set; } = new List<Author>();
    public ICollection<BookCopy> Copies { get; set; } = new List<BookCopy>();
}
