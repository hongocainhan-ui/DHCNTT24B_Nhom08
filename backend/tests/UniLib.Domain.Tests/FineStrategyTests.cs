using UniLib.Domain.Enums;
using UniLib.Domain.Fines;
using UniLib.Domain.ValueObjects;
using static UniLib.Domain.Tests.TestData;

namespace UniLib.Domain.Tests;

/// <summary>Đề bài R5 "trả trễ bị tính phạt": LateFeeStrategy (BR-31), DamageCompensationStrategy (BR-32), FineCalculator.</summary>
public class FineStrategyTests
{
    // Mượn ngày 10/12 → hạn trả 24/12.
    private static readonly DateOnly DueDate = Today.AddDays(14);

    [Theory]
    [InlineData(-3, 0)]      // trả sớm
    [InlineData(0, 0)]       // trả đúng hạn
    [InlineData(1, 1_000)]   // trễ 1 ngày
    [InlineData(3, 3_000)]   // kịch bản demo: trễ 3 ngày = 3.000đ
    [InlineData(10, 10_000)] // trễ 10 ngày
    public void LateFee_SoNgayTre_Nhan1000(int daysAfterDue, decimal expected)
    {
        var (_, item, copy) = LoanWithOneBook(Today);
        var returnDate = DueDate.AddDays(daysAfterDue);

        var fine = new LateFeeStrategy().Calculate(item, copy, CopyCondition.Good, returnDate);

        Assert.Equal(expected, fine?.Amount ?? 0);
        Assert.Equal(expected, new LateFeeStrategy().Preview(item, returnDate));
    }

    [Fact]
    public void LateFee_TaoKhoanPhatDungLoai_ChuaNop_GanDungBanDoc()
    {
        var (loan, item, copy) = LoanWithOneBook(Today);

        var fine = new LateFeeStrategy().Calculate(item, copy, CopyCondition.Good, DueDate.AddDays(3))!;

        Assert.Equal(FineType.Late, fine.Type);
        Assert.Equal(3, fine.OverdueDays);
        Assert.False(fine.IsPaid);
        Assert.Equal(loan.ReaderId, fine.ReaderId);
        Assert.Equal(item.Id, fine.LoanItemId);
    }

    [Fact]
    public void LateFee_PhiMoiNgay_LayTuCauHinh()
    {
        var (_, item, copy) = LoanWithOneBook(Today);

        var fine = new LateFeeStrategy(feePerDay: 2_000).Calculate(item, copy, CopyCondition.Good, DueDate.AddDays(2));

        Assert.Equal(4_000, fine!.Amount);
    }

    [Theory]
    [InlineData(CopyCondition.Good, 0)]
    [InlineData(CopyCondition.MinorDamage, 60_000)]  // 50% × 120.000
    [InlineData(CopyCondition.HeavyDamage, 120_000)] // 100%
    [InlineData(CopyCondition.Lost, 120_000)]        // 100%
    public void Damage_GiaBia_NhanTyLe(CopyCondition condition, decimal expected)
    {
        var (_, item, copy) = LoanWithOneBook(Today, coverPrice: 120_000);

        var fine = new DamageCompensationStrategy().Calculate(item, copy, condition, DueDate);

        Assert.Equal(expected, fine?.Amount ?? 0);
        if (condition == CopyCondition.Lost) Assert.Equal(FineType.Lost, fine!.Type);
    }

    [Fact]
    public void FineCalculator_TreVaHu_CongCaHaiKhoan()
    {
        var (_, item, copy) = LoanWithOneBook(Today, coverPrice: 100_000);
        var calculator = FineCalculator.FromPolicy(LoanPolicy.Default);

        var fines = calculator.CalculateAll(item, copy, CopyCondition.MinorDamage, DueDate.AddDays(5));

        Assert.Equal(2, fines.Count);
        Assert.Contains(fines, f => f.Type == FineType.Late && f.Amount == 5_000);
        Assert.Contains(fines, f => f.Type == FineType.Damage && f.Amount == 50_000);
    }

    [Fact]
    public void FineCalculator_DungHan_NguyenVen_KhongPhat()
    {
        var (_, item, copy) = LoanWithOneBook(Today);

        Assert.Empty(FineCalculator.FromPolicy(LoanPolicy.Default).CalculateAll(item, copy, CopyCondition.Good, DueDate));
    }

    [Fact]
    public void MarkPaid_ThuHaiLan_LoiBR34()
    {
        var (_, item, copy) = LoanWithOneBook(Today);
        var fine = new LateFeeStrategy().Calculate(item, copy, CopyCondition.Good, DueDate.AddDays(1))!;
        var librarianId = Guid.NewGuid();

        fine.MarkPaid(librarianId, DateTime.UtcNow);

        Assert.True(fine.IsPaid);
        Assert.Equal(librarianId, fine.CollectedById);
        Assert.Equal("BR-34", Assert.Throws<Exceptions.BusinessRuleException>(
            () => fine.MarkPaid(librarianId, DateTime.UtcNow)).Code);
    }
}
