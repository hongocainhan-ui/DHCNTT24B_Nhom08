using UniLib.Domain.Common;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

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

    /// <summary>Phạt trả trễ (BR-31): số ngày trễ × phí / ngày.</summary>
    public static Fine Late(LoanItem item, int overdueDays, decimal amount) =>
        Create(item, FineType.Late, overdueDays, amount);

    /// <summary>Bồi thường hư hỏng (Damage) hoặc mất sách (Lost) (BR-32).</summary>
    public static Fine Compensation(LoanItem item, FineType type, decimal amount)
    {
        if (type == FineType.Late)
            throw new ArgumentException("Dùng Fine.Late cho phạt trễ.", nameof(type));
        return Create(item, type, 0, amount);
    }

    /// <summary>Thủ thư bấm "Đã thu" (BR-34).</summary>
    public void MarkPaid(Guid collectedById, DateTime paidAtUtc)
    {
        if (IsPaid)
            throw new BusinessRuleException("BR-34", "Khoản phạt này đã được thu trước đó.");

        IsPaid = true;
        PaidAt = paidAtUtc;
        CollectedById = collectedById;
    }

    private static Fine Create(LoanItem item, FineType type, int overdueDays, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        var readerId = item.LoanRequest?.ReaderId
            ?? throw new InvalidOperationException("Cần nạp LoanItem.LoanRequest để biết bạn đọc bị phạt.");

        return new Fine
        {
            LoanItemId = item.Id,
            LoanItem = item,
            ReaderId = readerId,
            Type = type,
            OverdueDays = overdueDays,
            Amount = amount,
        };
    }
}
