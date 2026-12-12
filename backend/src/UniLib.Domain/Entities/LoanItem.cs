using UniLib.Domain.Common;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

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

    /// <summary>Cuốn này đã được trả chưa.</summary>
    public bool IsReturned => ReturnDate is not null;

    /// <summary>Số ngày trễ nếu trả vào <paramref name="returnDate"/> = max(0, ngày trả − hạn trả) (BR-31).</summary>
    public int OverdueDays(DateOnly returnDate) =>
        DueDate is { } due ? Math.Max(0, returnDate.DayNumber - due.DayNumber) : 0;

    /// <summary>Đang mượn mà đã quá hạn trả (chặn mượn mới theo BR-22).</summary>
    public bool IsOverdue(DateOnly today) => !IsReturned && OverdueDays(today) > 0;

    /// <summary>Bắt đầu tính hạn: ngày mượn = hôm nay, hạn trả = hôm nay + số ngày mượn (BR-23).</summary>
    internal void StartBorrowing(DateOnly today, int loanDays)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(loanDays, 1);
        BorrowDate = today;
        DueDate = today.AddDays(loanDays);
    }

    /// <summary>
    /// (Nên có) Bạn đọc tự gia hạn cuốn này (BR-50, BR-51): hạn trả + <paramref name="renewDays"/> ngày,
    /// tối đa <paramref name="maxRenewals"/> lần, chỉ khi chưa quá hạn. Thẻ và tiền phạt do handler kiểm tra trước.
    /// </summary>
    public void Renew(DateOnly today, int renewDays, int maxRenewals)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(renewDays, 1);

        if (IsReturned || DueDate is null)
            throw new BusinessRuleException("BR-50", "Chỉ gia hạn được sách đang mượn.", "Không gia hạn được");
        if (IsOverdue(today))
            throw new BusinessRuleException("BR-51", "Sách đã quá hạn, không gia hạn được. Hãy mang sách đến trả.", "Không gia hạn được");
        if (RenewalCount >= maxRenewals)
            throw new BusinessRuleException("BR-50", $"Mỗi cuốn chỉ được gia hạn tối đa {maxRenewals} lần.", "Không gia hạn được");

        DueDate = DueDate.Value.AddDays(renewDays);
        RenewalCount++;
    }

    /// <summary>Ghi nhận trả sách; tiền phạt do <see cref="LoanRequest.ReturnItem"/> tính.</summary>
    internal void MarkReturned(DateOnly returnDate, CopyCondition condition, Guid? receivedById)
    {
        if (IsReturned)
            throw new BusinessRuleException("BR-33", "Cuốn sách này đã được trả trước đó.", "Sách đã trả");
        if (BorrowDate is null)
            throw new BusinessRuleException("BR-33", "Cuốn sách này chưa được giao cho bạn đọc.", "Sách chưa mượn");

        ReturnDate = returnDate;
        ConditionAfter = condition;
        ReceivedById = receivedById;
    }
}
