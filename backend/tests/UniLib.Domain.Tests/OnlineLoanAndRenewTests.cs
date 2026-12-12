using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;
using UniLib.Domain.Fines;
using UniLib.Domain.ValueObjects;
using static UniLib.Domain.Tests.TestData;

namespace UniLib.Domain.Tests;

/// <summary>Số đếm đầu sách (BR-13), đặt trực tuyến (BR-24 → BR-26), gia hạn (BR-50, BR-51).</summary>
public class OnlineLoanAndRenewTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 3, 0, 0, DateTimeKind.Utc);

    private static Book BookWithCounts(int available = 3) => new()
    {
        Title = "Refactoring", CoverPrice = 520_000, TotalQty = available, AvailableQty = available,
    };

    private static LoanRequest Reserved(BookCopy copy)
    {
        var loan = LoanRequest.CreateOnline("LN-2", Guid.NewGuid(), null, Now.AddHours(3), Now.AddDays(1));
        loan.AddReservedItem(copy);
        return loan;
    }

    // ---------- BR-13: số đếm trên đầu sách đi cùng trạng thái bản sao ----------

    [Fact]
    public void Muon_GiamSanSang_TangDangMuon_TangLuotMuon()
    {
        var book = BookWithCounts();
        var loan = LoanRequest.CreateAtCounter("LN-1", Guid.NewGuid(), null, null);

        loan.AddItem(Copy(book), Today, 14);

        Assert.Equal(2, book.AvailableQty);
        Assert.Equal(1, book.BorrowedQty);
        Assert.Equal(1, book.BorrowCount);
    }

    [Fact]
    public void TraMatSach_ChuyenSangThanhLy_GiamTongSo()
    {
        var book = BookWithCounts();
        var loan = LoanRequest.CreateAtCounter("LN-1", Guid.NewGuid(), null, null);
        var item = loan.AddItem(Copy(book), Today, 14);

        loan.ReturnItem(item.Id, CopyCondition.Lost, Today.AddDays(3), null, FineCalculator.FromPolicy(LoanPolicy.Default));

        Assert.Equal(0, book.BorrowedQty);
        Assert.Equal(1, book.WithdrawnQty);
        Assert.Equal(2, book.TotalQty);
        Assert.Equal(2, book.AvailableQty);
    }

    // ---------- Đặt trực tuyến ----------

    [Fact]
    public void DatTruoc_BanSaoDangGiuCho_ChuaCoHanTra()
    {
        var book = BookWithCounts();
        var copy = Copy(book);

        var loan = Reserved(copy);

        Assert.Equal(LoanStatus.Reserved, loan.Status);
        Assert.Equal(CopyStatus.OnHold, copy.Status);
        Assert.Null(loan.Items.Single().DueDate);
        Assert.Equal(2, book.AvailableQty);
    }

    [Fact]
    public void Huy_TrongThoiHan_BanSaoVeSanSang()
    {
        var book = BookWithCounts();
        var copy = Copy(book);
        var loan = Reserved(copy);

        loan.Cancel(Now.AddHours(2));

        Assert.Equal(LoanStatus.Cancelled, loan.Status);
        Assert.Equal(CopyStatus.Available, copy.Status);
        Assert.Equal(3, book.AvailableQty);
    }

    [Fact]
    public void Huy_QuaBaGio_LoiBR24()
    {
        var loan = Reserved(Copy(BookWithCounts()));

        Assert.Equal("BR-24", Assert.Throws<BusinessRuleException>(() => loan.Cancel(Now.AddHours(4))).Code);
    }

    [Fact]
    public void QuaHanLay_PhieuQuaHanLay_BanSaoVeKe()
    {
        var copy = Copy(BookWithCounts());
        var loan = Reserved(copy);

        Assert.False(loan.ExpirePickup(Now.AddHours(12)));
        Assert.True(loan.ExpirePickup(Now.AddDays(2)));
        Assert.Equal(LoanStatus.PickupExpired, loan.Status);
        Assert.Equal(CopyStatus.Available, copy.Status);
    }

    [Fact]
    public void GiaoSach_HanTraTinhTuHomGiao()
    {
        var book = BookWithCounts();
        var copy = Copy(book);
        var loan = Reserved(copy);
        var handoverDay = Today.AddDays(1);

        loan.Handover(handoverDay, 14, Guid.NewGuid());

        Assert.Equal(LoanStatus.Borrowing, loan.Status);
        Assert.Equal(CopyStatus.Borrowed, copy.Status);
        Assert.Equal(handoverDay.AddDays(14), loan.Items.Single().DueDate);
        Assert.Equal(1, book.BorrowedQty);
    }

    // ---------- Gia hạn ----------

    [Fact]
    public void GiaHan_Cong7Ngay_ToiDa2Lan()
    {
        var (_, item, _) = LoanWithOneBook(Today);
        var due = item.DueDate!.Value;

        item.Renew(Today, 7, 2);
        item.Renew(Today, 7, 2);

        Assert.Equal(due.AddDays(14), item.DueDate);
        Assert.Equal(2, item.RenewalCount);
        Assert.Equal("BR-50", Assert.Throws<BusinessRuleException>(() => item.Renew(Today, 7, 2)).Code);
    }

    [Fact]
    public void GiaHan_SachQuaHan_LoiBR51()
    {
        var (_, item, _) = LoanWithOneBook(Today);

        Assert.Equal("BR-51", Assert.Throws<BusinessRuleException>(
            () => item.Renew(item.DueDate!.Value.AddDays(1), 7, 2)).Code);
    }
}
