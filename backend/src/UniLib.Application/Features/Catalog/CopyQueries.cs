using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Catalog;

// ============================================================
// Bản sao vật lý — R3 (thủ thư quản lý từng cuốn sách).
// Query là đọc dữ liệu, không mở transaction (CQRS phía Query).
// ============================================================

/// <summary>Một dòng lịch sử mượn/trả của một bản sao vật lý.</summary>
public sealed record CopyHistoryItemDto(
    Guid LoanRequestId,
    string LoanCode,
    string ReaderName,
    string? ReaderCode,
    LoanStatus Status,
    DateOnly? BorrowDate,
    DateOnly? DueDate,
    DateOnly? ReturnDate,
    int RenewalCount,
    CopyCondition? ConditionAfter);

/// <summary>GET /books/{bookId}/copies — toàn bộ bản sao của một đầu sách đang hoạt động.</summary>
public sealed record GetBookCopiesQuery(Guid BookId) : IQuery<IReadOnlyList<CopyDto>>;

internal sealed class GetBookCopiesQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetBookCopiesQuery, IReadOnlyList<CopyDto>>
{
    public async Task<Result<IReadOnlyList<CopyDto>>> Handle(
        GetBookCopiesQuery request, CancellationToken cancellationToken)
    {
        var bookExists = await db.Books.AsNoTracking()
            .AnyAsync(b => b.Id == request.BookId && b.IsActive, cancellationToken);

        if (!bookExists)
            return Error.NotFound($"Không tìm thấy đầu sách có id '{request.BookId}'.");

        var copies = await db.BookCopies.AsNoTracking()
            .Where(c => c.BookId == request.BookId)
            .Include(c => c.Shelf)
            .OrderBy(c => c.Barcode)
            .Select(c => new CopyDto(
                c.Id,
                c.Barcode,
                c.Status,
                c.Condition,
                c.Shelf != null ? c.Shelf.Code : null))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CopyDto>>(copies);
    }
}

/// <summary>GET /copies/{copyId}/history — lịch sử từng lượt mượn/trả của cuốn vật lý.</summary>
public sealed record GetCopyHistoryQuery(Guid CopyId) : IQuery<IReadOnlyList<CopyHistoryItemDto>>;

internal sealed class GetCopyHistoryQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetCopyHistoryQuery, IReadOnlyList<CopyHistoryItemDto>>
{
    public async Task<Result<IReadOnlyList<CopyHistoryItemDto>>> Handle(
        GetCopyHistoryQuery request, CancellationToken cancellationToken)
    {
        var copyExists = await db.BookCopies.AsNoTracking()
            .AnyAsync(c => c.Id == request.CopyId, cancellationToken);

        if (!copyExists)
            return Error.NotFound($"Không tìm thấy bản sao có id '{request.CopyId}'.");

        var history = await db.LoanItems.AsNoTracking()
            .Where(i => i.BookCopyId == request.CopyId)
            .Include(i => i.LoanRequest).ThenInclude(r => r.Reader)
            .OrderByDescending(i => i.BorrowDate)
            .ThenByDescending(i => i.CreatedAt)
            .Select(i => new CopyHistoryItemDto(
                i.LoanRequestId,
                i.LoanRequest.Code,
                i.LoanRequest.Reader.FullName,
                i.LoanRequest.Reader.ReaderCode,
                i.LoanRequest.Status,
                i.BorrowDate,
                i.DueDate,
                i.ReturnDate,
                i.RenewalCount,
                i.ConditionAfter))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CopyHistoryItemDto>>(history);
    }
}
