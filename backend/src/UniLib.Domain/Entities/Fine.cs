using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>
/// Một khoản phạt (đề bài R5, BR-31, BR-34). Phạt trễ = số ngày trễ × 1.000đ / cuốn.
/// Còn khoản chưa nộp thì không được mượn (BR-22).
/// </summary>
public class Fine : BaseEntity
{
    public Guid LoanItemId { get; set; }
    public LoanItem LoanItem { get; set; } = null!;

    public Guid ReaderId { get; set; }
    public Reader Reader { get; set; } = null!;

    public FineType Type { get; set; }
    public int OverdueDays { get; set; }
    public decimal Amount { get; set; }

    public bool IsPaid { get; set; }
    public DateTime? PaidAt { get; set; }
    /// <summary>Thủ thư bấm "Đã thu".</summary>
    public Guid? CollectedById { get; set; }
}
