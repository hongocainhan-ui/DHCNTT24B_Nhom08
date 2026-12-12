using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;
using UniLib.Domain.Fines;
using UniLib.Domain.ValueObjects;
using static UniLib.Domain.Tests.TestData;

namespace UniLib.Domain.Tests;

/// <summary>Phiếu mượn: mượn tại quầy (R1, BR-20 → BR-23) và trả sách (R2, BR-30 → BR-35).</summary>
public class LoanRequestTests
{
    private static readonly FineCalculator Calculator = FineCalculator.FromPolicy(LoanPolicy.Default);

    [Fact]
    public void AddItem_HanTra_BangNgayMuonCong14_VaBanSaoChuyenDangMuon()
    {
        var (loan, item, copy) = LoanWithOneBook(Today);

        Assert.Equal(Today, item.BorrowDate);
        Assert.Equal(new DateOnly(2026, 12, 24), item.DueDate);
        Assert.Equal(CopyStatus.Borrowed, copy.Status);
        Assert.Equal(LoanStatus.Borrowing, loan.Status);
        Assert.Equal(1, loan.ActiveItemCount);
    }

    [Fact]
    public void AddItem_BanSaoKhongSanSang_LoiBR22()
    {
        var loan = LoanRequest.CreateAtCounter("LN-1", Guid.NewGuid(), null, null);
        var copy = Copy();
        copy.Status = CopyStatus.Borrowed;

        Assert.Equal("BR-22", Assert.Throws<BusinessRuleException>(() => loan.AddItem(copy, Today, 14)).Code);
    }

    [Fact]
    public void AddItem_Hai_BanCungDauSach_LoiBR22()
    {
        var loan = LoanRequest.CreateAtCounter("LN-1", Guid.NewGuid(), null, null);
        var book = Book();
        loan.AddItem(Copy(book, "TL-000001-01"), Today, 14);

        var ex = Assert.Throws<BusinessRuleException>(() => loan.AddItem(Copy(book, "TL-000001-02"), Today, 14));
        Assert.Equal("BR-22", ex.Code);
    }

    [Fact]
    public void ReturnItem_DungHan_KhongPhat_BanSaoSanSang_PhieuDaTra()
    {
        var (loan, item, copy) = LoanWithOneBook(Today);
        var librarianId = Guid.NewGuid();

        var fines = loan.ReturnItem(item.Id, CopyCondition.Good, item.DueDate!.Value, librarianId, Calculator);

        Assert.Empty(fines);
        Assert.True(item.IsReturned);
        Assert.Equal(librarianId, item.ReceivedById);
        Assert.Equal(CopyStatus.Available, copy.Status);
        Assert.Equal(LoanStatus.Returned, loan.Status);
    }

    [Fact]
    public void ReturnItem_Tre3Ngay_Phat3000_GanVaoCuonSach()
    {
        var (loan, item, _) = LoanWithOneBook(Today);

        var fines = loan.ReturnItem(item.Id, CopyCondition.Good, item.DueDate!.Value.AddDays(3), null, Calculator);

        var fine = Assert.Single(fines);
        Assert.Equal(3_000, fine.Amount);
        Assert.Contains(fine, item.Fines);
    }

    [Theory]
    [InlineData(CopyCondition.HeavyDamage)]
    [InlineData(CopyCondition.Lost)]
    public void ReturnItem_HuNangHoacMat_BanSaoLoaiKhoiLuuThong(CopyCondition condition)
    {
        var (loan, item, copy) = LoanWithOneBook(Today);

        loan.ReturnItem(item.Id, condition, Today.AddDays(5), null, Calculator);

        Assert.Equal(CopyStatus.Withdrawn, copy.Status);
        Assert.Equal(condition, copy.Condition);
    }

    [Fact]
    public void ReturnItem_ConCuonChuaTra_PhieuVanDangMuon()
    {
        var loan = LoanRequest.CreateAtCounter("LN-1", Guid.NewGuid(), null, null);
        var first = loan.AddItem(Copy(Book(), "TL-000001-01"), Today, 14);
        var second = loan.AddItem(Copy(Book(), "TL-000002-01"), Today, 14);

        loan.ReturnItem(first.Id, CopyCondition.Good, Today.AddDays(3), null, Calculator);
        Assert.Equal(LoanStatus.Borrowing, loan.Status);
        Assert.Equal(1, loan.ActiveItemCount);

        loan.ReturnItem(second.Id, CopyCondition.Good, Today.AddDays(4), null, Calculator);
        Assert.Equal(LoanStatus.Returned, loan.Status);
    }

    [Fact]
    public void ReturnItem_TraHaiLan_LoiBR33()
    {
        var (loan, item, _) = LoanWithOneBook(Today);
        loan.ReturnItem(item.Id, CopyCondition.Good, Today.AddDays(1), null, Calculator);

        Assert.Equal("BR-33", Assert.Throws<BusinessRuleException>(
            () => loan.ReturnItem(item.Id, CopyCondition.Good, Today.AddDays(2), null, Calculator)).Code);
    }

    [Fact]
    public void ReturnItem_KhongCoTrongPhieu_NotFound()
    {
        var (loan, _, _) = LoanWithOneBook(Today);

        Assert.Throws<NotFoundException>(() => loan.ReturnItem(Guid.NewGuid(), CopyCondition.Good, Today, null, Calculator));
    }

    [Fact]
    public void IsOverdue_ChiKhiChuaTraVaQuaHan()
    {
        var (loan, item, _) = LoanWithOneBook(Today);
        var due = item.DueDate!.Value;

        Assert.False(item.IsOverdue(due));
        Assert.True(item.IsOverdue(due.AddDays(1)));

        loan.ReturnItem(item.Id, CopyCondition.Good, due.AddDays(1), null, Calculator);
        Assert.False(item.IsOverdue(due.AddDays(10)));
    }
}
