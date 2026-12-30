using UniLib.Domain.Entities;

namespace UniLib.Domain.Tests;

public sealed class ReaderBorrowRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);

    private static Reader CreateReaderWithActiveCard(DateOnly? issuedAt = null)
    {
        var reader = new Reader
        {
            ReaderCode = "SV001",
            FullName = "Nguyễn Văn An",
            Email = "sv001@unilib.local",
            PasswordHash = "hash",
        };
        var card = LibraryCard.Issue(reader, "LC-2026-000001", issuedAt ?? Today.AddMonths(-1), validMonths: 12);
        reader.Cards.Add(card);
        return reader;
    }

    [Fact]
    public void CanBorrow_WithoutCard_FailsWithBr43()
    {
        var reader = new Reader
        {
            ReaderCode = "SV006",
            FullName = "Đặng Quốc Gia",
            Email = "sv006@unilib.local",
            PasswordHash = "hash",
        };

        var check = reader.CanBorrow(holding: 0, newCount: 1, hasOverdue: false, hasUnpaidFine: false, Today);

        Assert.False(check.Allowed);
        Assert.Equal("BR-43", check.Code);
    }

    [Fact]
    public void CanBorrow_WithExpiredCard_FailsWithBr43()
    {
        var reader = CreateReaderWithActiveCard(Today.AddMonths(-13));

        var check = reader.CanBorrow(holding: 0, newCount: 1, hasOverdue: false, hasUnpaidFine: false, Today);

        Assert.False(check.Allowed);
        Assert.Equal("BR-43", check.Code);
    }

    [Fact]
    public void CanBorrow_WithLockedCard_FailsWithBr43()
    {
        var reader = CreateReaderWithActiveCard();
        reader.CurrentCard!.Lock("Mất thẻ");

        var check = reader.CanBorrow(holding: 0, newCount: 1, hasOverdue: false, hasUnpaidFine: false, Today);

        Assert.False(check.Allowed);
        Assert.Equal("BR-43", check.Code);
    }

    [Fact]
    public void CanBorrow_WithOnlyRevokedCard_FailsWithBr43()
    {
        var reader = CreateReaderWithActiveCard();
        reader.CurrentCard!.Revoke();

        var check = reader.CanBorrow(holding: 0, newCount: 1, hasOverdue: false, hasUnpaidFine: false, Today);

        Assert.False(check.Allowed);
        Assert.Equal("BR-43", check.Code);
    }

    [Fact]
    public void CanBorrow_WithOverdueBook_FailsWithBr22()
    {
        var reader = CreateReaderWithActiveCard();

        var check = reader.CanBorrow(holding: 1, newCount: 1, hasOverdue: true, hasUnpaidFine: false, Today);

        Assert.False(check.Allowed);
        Assert.Equal("BR-22", check.Code);
    }

    [Fact]
    public void CanBorrow_WithUnpaidFine_FailsWithBr22()
    {
        var reader = CreateReaderWithActiveCard();

        var check = reader.CanBorrow(holding: 0, newCount: 1, hasOverdue: false, hasUnpaidFine: true, Today);

        Assert.False(check.Allowed);
        Assert.Equal("BR-22", check.Code);
    }

    [Theory]
    [InlineData(0, 5, true)]
    [InlineData(4, 1, true)]
    [InlineData(3, 2, true)]
    [InlineData(4, 2, false)]
    [InlineData(5, 1, false)]
    [InlineData(0, 6, false)]
    public void CanBorrow_ChecksMaxFiveBooksLimit_Br21(int holding, int newCount, bool expectedAllowed)
    {
        var reader = CreateReaderWithActiveCard();

        var check = reader.CanBorrow(holding, newCount, hasOverdue: false, hasUnpaidFine: false, Today, maxBooks: 5);

        Assert.Equal(expectedAllowed, check.Allowed);
        if (!expectedAllowed) Assert.Equal("BR-21", check.Code);
    }
}
