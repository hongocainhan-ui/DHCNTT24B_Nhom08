using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Fines;

/// <summary>
/// Phạt trả trễ (BR-31): số ngày trễ × phí mỗi ngày (mặc định 1.000đ) cho mỗi cuốn.
/// Số ngày trễ = max(0, ngày trả − hạn trả); trả đúng hoặc trước hạn = 0đ (không tạo khoản phạt).
/// </summary>
public sealed class LateFeeStrategy : IFineStrategy
{
    public decimal FeePerDay { get; }

    public LateFeeStrategy(decimal feePerDay = 1000m)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(feePerDay);
        FeePerDay = feePerDay;
    }

    /// <summary>Tiền phạt trễ dự kiến nếu trả vào <paramref name="returnDate"/> (dùng cho /circulation/lookup).</summary>
    public decimal Preview(LoanItem item, DateOnly returnDate) => item.OverdueDays(returnDate) * FeePerDay;

    public Fine? Calculate(LoanItem item, BookCopy copy, CopyCondition condition, DateOnly returnDate)
    {
        var days = item.OverdueDays(returnDate);
        var amount = days * FeePerDay;
        return amount == 0 ? null : Fine.Late(item, days, amount);
    }
}
