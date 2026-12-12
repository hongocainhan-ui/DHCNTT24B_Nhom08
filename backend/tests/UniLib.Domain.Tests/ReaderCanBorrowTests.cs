using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;
using static UniLib.Domain.Tests.TestData;

namespace UniLib.Domain.Tests;

/// <summary>Reader.CanBorrow — đề bài R4 "mỗi bạn đọc mượn tối đa 5 cuốn" (BR-21) và điều kiện mượn (BR-22, BR-43).</summary>
public class ReaderCanBorrowTests
{
    [Theory]
    [InlineData(0, 5)]
    [InlineData(3, 2)]
    [InlineData(4, 1)]
    public void DangGiu_CongSachMoi_KhongQua5_DuocMuon(int holding, int newCount)
    {
        var reader = Reader();

        var check = reader.CanBorrow(ActiveCard(reader), holding, newCount, false, false, Today);

        Assert.True(check.IsAllowed);
        Assert.Null(check.Code);
    }

    [Theory]
    [InlineData(4, 2)]
    [InlineData(5, 1)]
    [InlineData(0, 6)]
    public void DangGiu_CongSachMoi_Qua5_LoiBR21(int holding, int newCount)
    {
        var reader = Reader();

        var check = reader.CanBorrow(ActiveCard(reader), holding, newCount, false, false, Today);

        Assert.False(check.IsAllowed);
        Assert.Equal("BR-21", check.Code);
        Assert.Contains($"đang giữ {holding}", check.Message);
    }

    [Fact]
    public void HanMuc_LayTuCauHinh_KhongCoDinh5()
    {
        var reader = Reader();

        Assert.True(reader.CanBorrow(ActiveCard(reader), 5, 1, false, false, Today, maxBooks: 6).IsAllowed);
        Assert.Equal("BR-21", reader.CanBorrow(ActiveCard(reader), 2, 2, false, false, Today, maxBooks: 3).Code);
    }

    [Fact]
    public void CoSachQuaHan_LoiBR22()
    {
        var reader = Reader();

        var check = reader.CanBorrow(ActiveCard(reader), 1, 1, hasOverdue: true, hasUnpaidFine: false, Today);

        Assert.Equal("BR-22", check.Code);
        Assert.Contains("quá hạn", check.Message);
    }

    [Fact]
    public void ConNoPhat_LoiBR22()
    {
        var reader = Reader();

        var check = reader.CanBorrow(ActiveCard(reader), 1, 1, hasOverdue: false, hasUnpaidFine: true, Today);

        Assert.Equal("BR-22", check.Code);
        Assert.Contains("phạt", check.Message);
    }

    [Fact]
    public void KhongCoThe_LoiBR43()
    {
        Assert.Equal("BR-43", Reader().CanBorrow(null, 0, 1, false, false, Today).Code);
    }

    [Fact]
    public void TheHetHan_LoiBR43()
    {
        var reader = Reader();
        var card = ActiveCard(reader, expiresAt: Today.AddDays(-1));

        Assert.Equal("BR-43", reader.CanBorrow(card, 0, 1, false, false, Today).Code);
    }

    [Theory]
    [InlineData(CardStatus.Locked)]
    [InlineData(CardStatus.Expired)]
    [InlineData(CardStatus.Revoked)]
    public void TheKhongActive_LoiBR43(CardStatus status)
    {
        var reader = Reader();
        var card = ActiveCard(reader);
        card.Status = status;

        Assert.Equal("BR-43", reader.CanBorrow(card, 0, 1, false, false, Today).Code);
    }

    [Fact]
    public void TheCuaNguoiKhac_LoiBR43()
    {
        var reader = Reader();
        var otherCard = ActiveCard(Reader());

        Assert.Equal("BR-43", reader.CanBorrow(otherCard, 0, 1, false, false, Today).Code);
    }

    [Fact]
    public void KiemTraTheTruoc_RoiQuaHan_RoiPhat_RoiHanMuc()
    {
        var reader = Reader();

        // Vi phạm cả 3 điều kiện → báo lỗi quá hạn trước (đúng thứ tự trong spec).
        Assert.Contains("quá hạn", reader.CanBorrow(ActiveCard(reader), 5, 1, true, true, Today).Message);
    }

    [Fact]
    public void ThrowIfFailed_NemBusinessRuleException_CoMaBR()
    {
        var reader = Reader();
        var check = reader.CanBorrow(ActiveCard(reader), 4, 2, false, false, Today);

        var ex = Assert.Throws<BusinessRuleException>(check.ThrowIfFailed);
        Assert.Equal("BR-21", ex.Code);
    }

    [Fact]
    public void SoSachMoi_PhaiLonHon0()
    {
        var reader = Reader();

        Assert.Throws<ArgumentOutOfRangeException>(() => reader.CanBorrow(ActiveCard(reader), 0, 0, false, false, Today));
    }
}
