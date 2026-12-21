using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Circulation;

/// <summary>Một khoản phạt hiển thị ở màn hình Thu phạt / Tiền phạt của tôi.</summary>
public sealed record FineDto(
    Guid Id,
    FineType Type,
    int OverdueDays,
    decimal Amount,
    bool IsPaid,
    DateTime? PaidAt,
    DateTime CreatedAt,
    Guid LoanItemId,
    string LoanCode,
    string Barcode,
    string Title,
    LoanReaderDto Reader)
{
    internal static FineDto From(Fine f, Reader r, string title, string barcode, string loanCode) =>
        new(f.Id, f.Type, f.OverdueDays, f.Amount, f.IsPaid, f.PaidAt, f.CreatedAt, f.LoanItemId,
            loanCode, barcode, title, new LoanReaderDto(r.Id, r.ReaderCode, r.FullName, r.Phone));

    internal static IQueryable<FineDto> Project(IQueryable<Fine> fines) => fines.Select(f => new FineDto(
        f.Id, f.Type, f.OverdueDays, f.Amount, f.IsPaid, f.PaidAt, f.CreatedAt, f.LoanItemId,
        f.LoanItem.LoanRequest.Code, f.LoanItem.BookCopy.Barcode, f.LoanItem.BookCopy.Book.Title,
        new LoanReaderDto(f.Reader.Id, f.Reader.ReaderCode, f.Reader.FullName, f.Reader.Phone)));
}

// ===== GET /fines?isPaid=&q= — thủ thư xem danh sách khoản phạt (UC8) =====

public sealed record GetFinesQuery(bool? IsPaid, string? Q) : PageRequest, IQuery<PagedResult<FineDto>>;

internal sealed class GetFinesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetFinesQuery, PagedResult<FineDto>>
{
    public async Task<Result<PagedResult<FineDto>>> Handle(GetFinesQuery request, CancellationToken ct)
    {
        var (page, size) = request.Normalize();
        var query = db.Fines.AsNoTracking();

        if (request.IsPaid is { } isPaid) query = query.Where(f => f.IsPaid == isPaid);
        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim().ToLower();
            query = query.Where(f => f.Reader.ReaderCode.ToLower().Contains(q)
                || f.Reader.FullName.ToLower().Contains(q)
                || f.LoanItem.LoanRequest.Code.ToLower().Contains(q)
                || f.LoanItem.BookCopy.Barcode.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var items = await FineDto.Project(query.OrderBy(f => f.IsPaid).ThenByDescending(f => f.CreatedAt))
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return new PagedResult<FineDto>(items, page, size, total);
    }
}

// ===== POST /fines/{id}/pay — thủ thư bấm "Đã thu" (BR-34) =====

public sealed record PayFineCommand(Guid FineId) : ICommand<FineDto>;

internal sealed class PayFineCommandHandler(IApplicationDbContext db, IDateTimeProvider clock, ICurrentUser currentUser)
    : ICommandHandler<PayFineCommand, FineDto>
{
    public async Task<Result<FineDto>> Handle(PayFineCommand request, CancellationToken ct)
    {
        var fine = await db.Fines
            .Include(f => f.Reader)
            .Include(f => f.LoanItem).ThenInclude(i => i.LoanRequest)
            .Include(f => f.LoanItem).ThenInclude(i => i.BookCopy).ThenInclude(c => c.Book)
            .FirstOrDefaultAsync(f => f.Id == request.FineId, ct);
        if (fine is null) return Error.NotFound($"Không tìm thấy khoản phạt có mã '{request.FineId}'.");

        if (currentUser.UserId is not { } staffId)
            return Error.Forbidden("Cần đăng nhập bằng tài khoản thủ thư để xác nhận thu tiền.");

        fine.MarkPaid(staffId, clock.UtcNow);
        await db.SaveChangesAsync(ct);

        var item = fine.LoanItem;
        return FineDto.From(fine, fine.Reader, item.BookCopy.Book.Title, item.BookCopy.Barcode, item.LoanRequest.Code);
    }
}

// ===== GET /me/fines — tiền phạt của tôi =====

public sealed record MyFinesDto(decimal UnpaidTotal, IReadOnlyList<FineDto> Items);

public sealed record GetMyFinesQuery(Guid ReaderId) : IQuery<MyFinesDto>;

internal sealed class GetMyFinesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetMyFinesQuery, MyFinesDto>
{
    public async Task<Result<MyFinesDto>> Handle(GetMyFinesQuery request, CancellationToken ct)
    {
        var items = await FineDto.Project(db.Fines.AsNoTracking()
                .Where(f => f.ReaderId == request.ReaderId)
                .OrderBy(f => f.IsPaid).ThenByDescending(f => f.CreatedAt))
            .ToListAsync(ct);

        return new MyFinesDto(items.Where(f => !f.IsPaid).Sum(f => f.Amount), items);
    }
}

// ===== POST /circulation/scan-card — quầy mượn: quét QR → bạn đọc + "đang giữ x/5" (UC5 bước 2) =====

/// <summary>
/// Màn hình Quầy mượn gọi ngay sau khi quét QR, trước khi quét sách. Trả về cả khi không được mượn
/// (kèm lý do) để thủ thư biết vì sao. Dùng POST vì token QR không nên nằm trên URL.
/// </summary>
public sealed record ScanCardQuery(string QrToken) : IQuery<ReaderBorrowStatusDto>;

public sealed record ReaderBorrowStatusDto(
    Guid ReaderId,
    string ReaderCode,
    string Name,
    string? PhotoUrl,
    string CardNo,
    CardStatus CardStatus,
    DateOnly CardExpiresAt,
    int Holding,
    int Max,
    bool HasOverdue,
    decimal UnpaidFineTotal,
    bool CanBorrow,
    string? DenyCode,
    string? DenyReason);

internal sealed class ScanCardQueryValidator : AbstractValidator<ScanCardQuery>
{
    public ScanCardQueryValidator() => RuleFor(x => x.QrToken).NotEmpty().WithMessage("Chưa quét mã QR thẻ bạn đọc.");
}

internal sealed class ScanCardQueryHandler(
    IApplicationDbContext db, IQrTokenService qr, ISystemConfigProvider configs, IDateTimeProvider clock)
    : IQueryHandler<ScanCardQuery, ReaderBorrowStatusDto>
{
    public async Task<Result<ReaderBorrowStatusDto>> Handle(ScanCardQuery request, CancellationToken ct)
    {
        var today = clock.Today;

        // QR giả / QR cũ → lỗi ngay; thẻ hết hạn / bị khóa vẫn trả thông tin kèm lý do.
        var cardResult = await QrCardResolver.ResolveAsync(db, qr, request.QrToken, today, requireUsable: false, ct);
        if (cardResult.IsFailure) return cardResult.Error!;
        var card = cardResult.Value;
        var reader = card.Reader;

        var policy = await configs.GetLoanPolicyAsync(ct);
        var stats = await db.GetBorrowStatsAsync(reader.Id, today, ct);
        var usable = await QrCardResolver.ResolveAsync(db, qr, request.QrToken, today, requireUsable: true, ct);

        // Kiểm tra "mượn thêm 1 cuốn" để biết còn mượn được không.
        var check = usable.IsFailure
            ? null
            : reader.CanBorrow(card, stats.Holding, 1, stats.HasOverdue, stats.HasUnpaidFine, today, policy.MaxBooksPerReader);

        return new ReaderBorrowStatusDto(
            reader.Id, reader.ReaderCode, reader.FullName, reader.PhotoUrl,
            card.CardNo, card.Status, card.ExpiresAt,
            stats.Holding, policy.MaxBooksPerReader, stats.HasOverdue, stats.UnpaidFineTotal,
            CanBorrow: check?.IsAllowed ?? false,
            DenyCode: usable.IsFailure ? usable.Error!.Code : check!.Code,
            DenyReason: usable.IsFailure ? usable.Error!.Message : check!.Message);
    }
}
