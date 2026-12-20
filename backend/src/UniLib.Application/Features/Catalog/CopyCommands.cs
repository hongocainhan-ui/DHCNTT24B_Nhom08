using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Catalog;

/// <summary>Dữ liệu từ form sửa bản sao; mọi trường đều tùy chọn, nhưng phải có ít nhất một trường.</summary>
public sealed record UpdateBookCopyRequest(
    CopyStatus? Status,
    CopyCondition? Condition,
    Guid? ShelfId);

/// <summary>PATCH /copies/{id} — đổi trạng thái, tình trạng vật lý hoặc vị trí kệ của một cuốn.</summary>
public sealed record UpdateBookCopyCommand(
    Guid Id,
    CopyStatus? Status,
    CopyCondition? Condition,
    Guid? ShelfId) : ICommand<CopyDto>;

public sealed class UpdateBookCopyCommandValidator : AbstractValidator<UpdateBookCopyCommand>
{
    public UpdateBookCopyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Thiếu mã bản sao.");

        RuleFor(x => x)
            .Must(x => x.Status.HasValue || x.Condition.HasValue || x.ShelfId.HasValue)
            .WithMessage("Chưa chọn trường cần cập nhật: trạng thái, tình trạng hoặc kệ.");
    }
}

internal sealed class UpdateBookCopyCommandHandler(IApplicationDbContext db)
    : ICommandHandler<UpdateBookCopyCommand, CopyDto>
{
    public async Task<Result<CopyDto>> Handle(
        UpdateBookCopyCommand request, CancellationToken cancellationToken)
    {
        var copy = await db.BookCopies
            .Include(c => c.Book)
            .Include(c => c.Shelf)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (copy is null)
            return Error.NotFound($"Không tìm thấy bản sao có id '{request.Id}'.");

        if (request.ShelfId is { } shelfId &&
            !await db.Shelves.AsNoTracking().AnyAsync(s => s.Id == shelfId, cancellationToken))
            return Error.NotFound("Không tìm thấy kệ sách được chọn.");

        // BR-15: không thanh lý cuốn đang ở trạng thái đang mượn.
        if (request.Status == CopyStatus.Withdrawn && copy.Status == CopyStatus.Borrowed)
            return Error.BusinessRule(
                "BR-15",
                "Không thể thanh lý bản sao đang được mượn; cần thu về trước.",
                "Sách còn ở bạn đọc");

        if (request.Status is { } status)
            copy.Status = status;

        if (request.Condition is { } condition)
            copy.Condition = condition;

        if (request.ShelfId is { } newShelfId)
            copy.ShelfId = newShelfId;

        // Đồng bộ cache số đếm trên đầu sách trong cùng transaction (BR-13).
        var siblings = await db.BookCopies
            .Where(c => c.BookId == copy.BookId)
            .ToListAsync(cancellationToken);

        copy.Book.AvailableQty = siblings.Count(c => c.Status == CopyStatus.Available);
        copy.Book.BorrowedQty = siblings.Count(c => c.Status == CopyStatus.Borrowed);
        copy.Book.WithdrawnQty = siblings.Count(c => c.Status == CopyStatus.Withdrawn);
        copy.Book.TotalQty = siblings.Count(c => c.Status != CopyStatus.Withdrawn);

        await db.SaveChangesAsync(cancellationToken);

        var updated = await db.BookCopies.AsNoTracking()
            .Where(c => c.Id == copy.Id)
            .Include(c => c.Shelf)
            .Select(c => new CopyDto(
                c.Id,
                c.Barcode,
                c.Status,
                c.Condition,
                c.Shelf != null ? c.Shelf.Code : null))
            .FirstAsync(cancellationToken);

        return Result.Success(updated);
    }
}
