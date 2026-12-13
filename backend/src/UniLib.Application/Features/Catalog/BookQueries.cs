using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Catalog;

// ============================================================
// Đầu sách & danh mục — đề bài R3 (thủ thư quản lý bản sao sách)
// Query = đọc dữ liệu, không mở transaction (CQRS phía Query).
// ============================================================

/// <summary>Một dòng trong danh sách sách (GET /books).</summary>
public sealed record BookListItemDto(
    Guid Id,
    string Code,
    string Title,
    string? Isbn,
    string CategoryName,
    int? PublishYear,
    decimal CoverPrice,
    string? CoverUrl,
    int AvailableQty,
    int BorrowedQty);

/// <summary>Một bản sao trên trang chi tiết sách.</summary>
public sealed record CopyDto(
    Guid Id,
    string Barcode,
    CopyStatus Status,
    CopyCondition Condition,
    string? ShelfCode);

/// <summary>Chi tiết đầu sách kèm toàn bộ bản sao (GET /books/{id}).</summary>
public sealed record BookDetailDto(
    Guid Id,
    string Code,
    string Title,
    string? Isbn,
    string CategoryName,
    string? PublisherName,
    IReadOnlyList<string> AuthorNames,
    int? PublishYear,
    int? PageCount,
    decimal CoverPrice,
    string? CoverUrl,
    string? Description,
    IReadOnlyList<CopyDto> Copies);

// ===== GET /books?q=&categoryId=&available=&sort=&page=&pageSize= =====

public sealed record GetBooksQuery(string? Q, Guid? CategoryId, bool? Available, string? Sort)
    : PageRequest, IQuery<PagedResult<BookListItemDto>>;

internal sealed class GetBooksQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetBooksQuery, PagedResult<BookListItemDto>>
{
    public async Task<Result<PagedResult<BookListItemDto>>> Handle(
        GetBooksQuery request, CancellationToken cancellationToken)
    {
        var (page, size) = request.Normalize();

        var query = db.Books.AsNoTracking().Where(b => b.IsActive);

        // Tìm theo mã sách / tiêu đề / ISBN (chưa làm unaccent — mức Nên có).
        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim().ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(q) ||
                b.Code.ToLower().Contains(q) ||
                (b.Isbn != null && b.Isbn.ToLower().Contains(q)));
        }

        if (request.CategoryId is { } categoryId)
            query = query.Where(b => b.CategoryId == categoryId);

        // available=true: chỉ lấy đầu sách còn bản sẵn sàng (BR-13, số đếm cache).
        if (request.Available == true)
            query = query.Where(b => b.AvailableQty > 0);

        var total = await query.CountAsync(cancellationToken);

        var ordered = request.Sort == "title"
            ? query.OrderBy(b => b.Title)
            : query.OrderByDescending(b => b.CreatedAt);

        var items = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(b => new BookListItemDto(
                b.Id,
                b.Code,
                b.Title,
                b.Isbn,
                b.Category.Name,
                b.PublishYear,
                b.CoverPrice,
                b.CoverUrl,
                b.AvailableQty,
                b.BorrowedQty))
            .ToListAsync(cancellationToken);

        return new PagedResult<BookListItemDto>(items, page, size, total);
    }
}

// ===== GET /books/{id} =====

public sealed record GetBookByIdQuery(Guid Id) : IQuery<BookDetailDto>;

internal sealed class GetBookByIdQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetBookByIdQuery, BookDetailDto>
{
    public async Task<Result<BookDetailDto>> Handle(
        GetBookByIdQuery request, CancellationToken cancellationToken)
    {
        var book = await db.Books.AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Publisher)
            .Include(b => b.Authors)
            .Include(b => b.Copies).ThenInclude(c => c.Shelf)
            .FirstOrDefaultAsync(b => b.Id == request.Id && b.IsActive, cancellationToken);

        if (book is null)
            return Error.NotFound($"Không tìm thấy đầu sách có id '{request.Id}'.");

        var detail = new BookDetailDto(
            book.Id,
            book.Code,
            book.Title,
            book.Isbn,
            book.Category.Name,
            book.Publisher != null ? book.Publisher.Name : null,
            book.Authors.Select(a => a.Name).OrderBy(n => n).ToList(),
            book.PublishYear,
            book.PageCount,
            book.CoverPrice,
            book.CoverUrl,
            book.Description,
            book.Copies
                .Select(c => new CopyDto(
                    c.Id, c.Barcode, c.Status, c.Condition,
                    c.Shelf != null ? c.Shelf.Code : null))
                .OrderBy(c => c.Barcode)
                .ToList());

        return Result.Success(detail);
    }
}
