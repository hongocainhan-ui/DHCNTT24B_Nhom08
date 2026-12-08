using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>
/// Phiếu mượn (đề bài R1). Mỗi lần thủ thư xác nhận ở quầy tạo một phiếu gồm nhiều cuốn (BR-20).
/// Phiếu chuyển Returned khi mọi cuốn đã trả (BR-33).
/// </summary>
public class LoanRequest : BaseEntity
{
    /// <summary>Dạng LN-2026-000123.</summary>
    public string Code { get; set; } = null!;

    public Guid ReaderId { get; set; }
    public Reader Reader { get; set; } = null!;
    /// <summary>Thẻ đã quét khi mượn (truy vết).</summary>
    public Guid? CardId { get; set; }
    public LibraryCard? Card { get; set; }

    public LoanChannel Channel { get; set; } = LoanChannel.Counter;
    public LoanStatus Status { get; set; } = LoanStatus.Borrowing;
    /// <summary>Thủ thư lập phiếu; null nếu bạn đọc tự đặt trực tuyến.</summary>
    public Guid? CreatedById { get; set; }

    /// <summary>Nên có — hạn đến nhận sách đặt trước (BR-25).</summary>
    public DateTime? PickupDeadline { get; set; }
    /// <summary>Nên có — hạn bạn đọc tự hủy đặt mượn (BR-24).</summary>
    public DateTime? CancelDeadline { get; set; }

    public ICollection<LoanItem> Items { get; set; } = new List<LoanItem>();
}
