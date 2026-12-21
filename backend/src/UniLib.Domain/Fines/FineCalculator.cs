using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.ValueObjects;

namespace UniLib.Domain.Fines;

/// <summary>
/// Gom tiền phạt của mọi strategy khi trả một cuốn (BR-31, BR-32).
/// Không biết có những loại phạt nào: chỉ gọi <see cref="IFineStrategy.Calculate"/> trên từng strategy (đa hình).
/// </summary>
public sealed class FineCalculator(IEnumerable<IFineStrategy> strategies)
{
    private readonly IReadOnlyList<IFineStrategy> _strategies = strategies.ToList();

    /// <summary>Bộ tính phạt chuẩn theo cấu hình hệ thống: phạt trễ + bồi thường hư / mất.</summary>
    public static FineCalculator FromPolicy(LoanPolicy policy) => new(
    [
        new LateFeeStrategy(policy.LateFeePerDay),
        new DamageCompensationStrategy(policy.DamageMinorRate, policy.DamageHeavyRate),
    ]);

    public IReadOnlyList<Fine> CalculateAll(LoanItem item, BookCopy copy, CopyCondition condition, DateOnly returnDate) =>
        _strategies
            .Select(s => s.Calculate(item, copy, condition, returnDate))
            .OfType<Fine>()
            .ToList();
}
