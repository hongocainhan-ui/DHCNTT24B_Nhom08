using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Tests;

/// <summary>Dữ liệu mẫu dùng chung cho các test phần mượn / trả / phạt.</summary>
internal static class TestData
{
    public static readonly DateOnly Today = new(2026, 12, 10);

    public static Reader Reader() => new()
    {
        Email = "a@unilib.test",
        FullName = "Bạn đọc A",
        PasswordHash = "x",
        ReaderCode = "SV001",
    };

    public static LibraryCard ActiveCard(Reader reader, DateOnly? expiresAt = null) => new()
    {
        ReaderId = reader.Id,
        Reader = reader,
        CardNo = "LC-2026-000001",
        IssuedAt = Today.AddMonths(-1),
        ExpiresAt = expiresAt ?? Today.AddMonths(11),
        Status = CardStatus.Active,
    };

    public static BookCopy Copy(Book? book = null, string barcode = "TL-000001-01")
    {
        book ??= Book();
        return new BookCopy { BookId = book.Id, Book = book, Barcode = barcode, Status = CopyStatus.Available };
    }

    public static Book Book(decimal coverPrice = 120_000m) => new()
    {
        Title = "Clean Code",
        CoverPrice = coverPrice,
    };

    /// <summary>Phiếu mượn 1 cuốn, mượn ngày <paramref name="borrowDate"/>, hạn 14 ngày.</summary>
    public static (LoanRequest Loan, LoanItem Item, BookCopy Copy) LoanWithOneBook(DateOnly borrowDate, decimal coverPrice = 120_000m)
    {
        var loan = LoanRequest.CreateAtCounter("LN-2026-000001", Guid.NewGuid(), null, null);
        var copy = Copy(Book(coverPrice));
        var item = loan.AddItem(copy, borrowDate, loanDays: 14);
        return (loan, item, copy);
    }
}
