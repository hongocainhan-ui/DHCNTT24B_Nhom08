using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>Một cuốn trong phiếu mượn (đề bài R1, R2). Chưa trả khi ReturnDate = null.</summary>
public class LoanItem : BaseEntity
{
    public Guid LoanRequestId { get; set; }
    public LoanRequest LoanRequest { get; set; } = null!;

    public Guid BookCopyId { get; set; }
    public BookCopy BookCopy { get; set; } = null!;

    /// <summary>Null khi phiếu còn ở trạng thái Reserved (đặt trực tuyến, chưa nhận).</summary>
    public DateOnly? BorrowDate { get; set; }
    /// <summary>Hạn trả = ngày mượn + 14 ngày (BR-23).</summary>
    public DateOnly? DueDate { get; set; }
    public DateOnly? ReturnDate { get; set; }

    /// <summary>Nên có — số lần gia hạn, tối đa 2 (BR-50).</summary>
    public int RenewalCount { get; set; }
    /// <summary>Tình trạng sách khi nhận lại.</summary>
    public CopyCondition? ConditionAfter { get; set; }
    /// <summary>Thủ thư nhận sách trả.</summary>
    public Guid? ReceivedById { get; set; }

    public ICollection<Fine> Fines { get; set; } = new List<Fine>();
}
