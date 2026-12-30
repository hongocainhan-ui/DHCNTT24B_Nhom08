using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Fines;

/// <summary>
/// (Nên có) Bồi thường khi sách hư / mất (BR-32): giá bìa × tỷ lệ.
/// Hư nhẹ 50% · hư nặng hoặc mất 100%. Cộng thêm vào phạt trễ nếu có (FineCalculator gom cả hai).
/// </summary>
public sealed class DamageCompensationStrategy : IFineStrategy
{
    public decimal MinorRate { get; }
    public decimal HeavyRate { get; }

    public DamageCompensationStrategy(decimal minorRate = 0.5m, decimal heavyRate = 1.0m)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minorRate);
        ArgumentOutOfRangeException.ThrowIfNegative(heavyRate);
        MinorRate = minorRate;
        HeavyRate = heavyRate;
    }

    public Fine? Calculate(LoanItem item, BookCopy copy, CopyCondition condition, DateOnly returnDate)
    {
        var (type, rate) = condition switch
        {
            CopyCondition.MinorDamage => (FineType.Damage, MinorRate),
            CopyCondition.HeavyDamage => (FineType.Damage, HeavyRate),
            CopyCondition.Lost => (FineType.Lost, HeavyRate),
            _ => (FineType.Damage, 0m),
        };

        var coverPrice = copy.Book?.CoverPrice
            ?? throw new InvalidOperationException("Cần nạp BookCopy.Book để biết giá bìa.");
        var amount = Math.Round(coverPrice * rate, 0, MidpointRounding.AwayFromZero);

        return amount == 0 ? null : Fine.Compensation(item, type, amount);
    }
}
