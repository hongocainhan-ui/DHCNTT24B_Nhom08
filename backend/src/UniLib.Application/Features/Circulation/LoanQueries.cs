using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Circulation;

/// <summary>Dòng trong danh sách phiếu mượn (màn hình phiếu quá hạn, lịch sử).</summary>
public sealed record LoanSummaryDto(
    Guid Id,
    string Code,
    LoanChannel Channel,
    LoanStatus Status,
    DateTime CreatedAt,
    LoanReaderDto Reader,
    int ItemCount,
    int ActiveCount,
    int OverdueCount,
    DateOnly? NextDueDate,
    DateTime? PickupDeadline);

/// <summary>Chi tiết phiếu mượn kèm từng cuốn.</summary>
public sealed record LoanDetailDto(
    Guid Id,
    string Code,
    LoanChannel Channel,
    LoanStatus Status,
    DateTime CreatedAt,
    DateTime? CancelDeadline,
    DateTime? PickupDeadline,
    LoanReaderDto Reader,
    IReadOnlyList<LoanItemDto> Items);

/// <summary>Một cuốn trong phiếu, kèm số ngày còn lại / số ngày trễ tính theo hôm nay.</summary>
public sealed record LoanItemDto(
    Guid Id,
    Guid LoanId,
    string LoanCode,
    Guid BookId,
    string Title,
    string Barcode,
    DateOnly? BorrowDate,
    DateOnly? DueDate,
    DateOnly? ReturnDate,
    CopyCondition? ConditionAfter,
    int RenewalCount,
    int? DaysLeft,
    int OverdueDays,
    decimal ExpectedLateFee,
    decimal FineTotal);

internal static class LoanMapping
{
    public static LoanItemDto ToDto(LoanItem i, LoanRequest loan, DateOnly today, decimal feePerDay)
    {
        var overdue = i.IsReturned ? i.OverdueDays(i.ReturnDate!.Value) : i.OverdueDays(today);
        return new LoanItemDto(
            i.Id, loan.Id, loan.Code, i.BookCopy.BookId, i.BookCopy.Book.Title, i.BookCopy.Barcode,
            i.BorrowDate, i.DueDate, i.ReturnDate, i.ConditionAfter, i.RenewalCount,
            DaysLeft: !i.IsReturned && i.DueDate is { } due ? due.DayNumber - today.DayNumber : null,
            OverdueDays: overdue,
            ExpectedLateFee: i.IsReturned ? 0 : overdue * feePerDay,
            FineTotal: i.Fines.Sum(f => f.Amount));
    }

    public static LoanDetailDto ToDetail(LoanRequest l, DateOnly today, decimal feePerDay) => new(
        l.Id, l.Code, l.Channel, l.Status, l.CreatedAt, l.CancelDeadline, l.PickupDeadline,
        new LoanReaderDto(l.Reader.Id, l.Reader.ReaderCode, l.Reader.FullName, l.Reader.Phone),
        l.Items.OrderBy(i => i.BookCopy.Barcode).Select(i => ToDto(i, l, today, feePerDay)).ToList());

    /// <summary>Nạp phiếu kèm đủ dữ liệu để hiển thị.</summary>
    public static IQueryable<LoanRequest> WithDetails(this IQueryable<LoanRequest> q) => q
        .Include(l => l.Reader)
        .Include(l => l.Items).ThenInclude(i => i.BookCopy).ThenInclude(c => c.Book)
        .Include(l => l.Items).ThenInclude(i => i.Fines);
}

// ===== GET /loans?status=&overdue=true&q= — thủ thư xem phiếu mượn, lọc quá hạn =====

public sealed record GetLoansQuery(LoanStatus? Status, bool? Overdue, string? Q) : PageRequest, IQuery<PagedResult<LoanSummaryDto>>;

internal sealed class GetLoansQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    : IQueryHandler<GetLoansQuery, PagedResult<LoanSummaryDto>>
{
    public async Task<Result<PagedResult<LoanSummaryDto>>> Handle(GetLoansQuery request, CancellationToken ct)
    {
        var (page, size) = request.Normalize();
        var today = clock.Today;
        var query = db.LoanRequests.AsNoTracking();

        if (request.Status is { } status) query = query.Where(l => l.Status == status);
        if (request.Overdue == true)
            query = query.Where(l => l.Status == LoanStatus.Borrowing
                && l.Items.Any(i => i.ReturnDate == null && i.DueDate < today));
        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim().ToLower();
            query = query.Where(l => l.Code.ToLower().Contains(q)
                || l.Reader.ReaderCode.ToLower().Contains(q)
                || l.Reader.FullName.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var ordered = request.Overdue == true
            ? query.OrderBy(l => l.Items.Where(i => i.ReturnDate == null).Min(i => i.DueDate))
            : query.OrderByDescending(l => l.CreatedAt);

        var items = await ordered
            .Skip((page - 1) * size).Take(size)
            .Select(l => new LoanSummaryDto(
                l.Id, l.Code, l.Channel, l.Status, l.CreatedAt,
                new LoanReaderDto(l.Reader.Id, l.Reader.ReaderCode, l.Reader.FullName, l.Reader.Phone),
                l.Items.Count,
                l.Items.Count(i => i.ReturnDate == null),
                l.Items.Count(i => i.ReturnDate == null && i.DueDate < today),
                l.Items.Where(i => i.ReturnDate == null).Min(i => i.DueDate),
                l.PickupDeadline))
            .ToListAsync(ct);

        return new PagedResult<LoanSummaryDto>(items, page, size, total);
    }
}

// ===== GET /loans/{id} — chi tiết phiếu =====

/// <summary><paramref name="ReaderId"/> có giá trị khi bạn đọc tự xem: chỉ xem được phiếu của mình.</summary>
public sealed record GetLoanQuery(Guid LoanId, Guid? ReaderId = null) : IQuery<LoanDetailDto>;

internal sealed class GetLoanQueryHandler(IApplicationDbContext db, ISystemConfigProvider configs, IDateTimeProvider clock)
    : IQueryHandler<GetLoanQuery, LoanDetailDto>
{
    public async Task<Result<LoanDetailDto>> Handle(GetLoanQuery request, CancellationToken ct)
    {
        var loan = await db.LoanRequests.AsNoTracking().WithDetails()
            .FirstOrDefaultAsync(l => l.Id == request.LoanId
                && (request.ReaderId == null || l.ReaderId == request.ReaderId), ct);
        if (loan is null) return Error.NotFound($"Không tìm thấy phiếu mượn có mã '{request.LoanId}'.");

        var policy = await configs.GetLoanPolicyAsync(ct);
        return LoanMapping.ToDetail(loan, clock.Today, policy.LateFeePerDay);
    }
}

// ===== GET /me/loans — lịch sử phiếu mượn của tôi =====

public sealed record GetMyLoansQuery(Guid ReaderId) : PageRequest, IQuery<PagedResult<LoanDetailDto>>;

internal sealed class GetMyLoansQueryHandler(IApplicationDbContext db, ISystemConfigProvider configs, IDateTimeProvider clock)
    : IQueryHandler<GetMyLoansQuery, PagedResult<LoanDetailDto>>
{
    public async Task<Result<PagedResult<LoanDetailDto>>> Handle(GetMyLoansQuery request, CancellationToken ct)
    {
        var (page, size) = request.Normalize();
        var query = db.LoanRequests.AsNoTracking().Where(l => l.ReaderId == request.ReaderId);

        var total = await query.CountAsync(ct);
        var loans = await query.OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .WithDetails()
            .ToListAsync(ct);

        var policy = await configs.GetLoanPolicyAsync(ct);
        var today = clock.Today;
        return new PagedResult<LoanDetailDto>(
            loans.Select(l => LoanMapping.ToDetail(l, today, policy.LateFeePerDay)).ToList(), page, size, total);
    }
}

// ===== GET /me/loan-items/active — sách đang mượn / đang giữ chỗ của tôi =====

public sealed record MyActiveItemsDto(int Holding, int Max, decimal UnpaidFineTotal, IReadOnlyList<MyActiveItemDto> Items);

public sealed record MyActiveItemDto(LoanItemDto Item, LoanStatus LoanStatus, bool CanRenew, string? RenewBlockedReason);

public sealed record GetMyActiveItemsQuery(Guid ReaderId) : IQuery<MyActiveItemsDto>;

internal sealed class GetMyActiveItemsQueryHandler(IApplicationDbContext db, ISystemConfigProvider configs, IDateTimeProvider clock)
    : IQueryHandler<GetMyActiveItemsQuery, MyActiveItemsDto>
{
    public async Task<Result<MyActiveItemsDto>> Handle(GetMyActiveItemsQuery request, CancellationToken ct)
    {
        var today = clock.Today;
        var policy = await configs.GetLoanPolicyAsync(ct);
        var stats = await db.GetBorrowStatsAsync(request.ReaderId, today, ct);
        var card = await db.GetCurrentCardAsync(request.ReaderId, ct);
        var cardOk = card is not null && card.IsUsable(today);

        var loans = await db.LoanRequests.AsNoTracking()
            .Where(l => l.ReaderId == request.ReaderId
                && (l.Status == LoanStatus.Borrowing || l.Status == LoanStatus.Reserved))
            .WithDetails()
            .ToListAsync(ct);

        var items = loans
            .SelectMany(l => l.Items.Where(i => !i.IsReturned).Select(i => (Loan: l, Item: i)))
            .OrderBy(x => x.Item.DueDate ?? DateOnly.MaxValue)
            .Select(x =>
            {
                // Điều kiện gia hạn (BR-50, BR-51) — chỉ để hiển thị nút; API renew kiểm tra lại.
                string? reason =
                    x.Loan.Status != LoanStatus.Borrowing ? "Sách đặt trước chưa nhận."
                    : x.Item.IsOverdue(today) ? "Sách đã quá hạn."
                    : x.Item.RenewalCount >= policy.MaxRenewals ? $"Đã gia hạn tối đa {policy.MaxRenewals} lần."
                    : !cardOk ? "Thẻ không hợp lệ hoặc đã hết hạn."
                    : stats.HasUnpaidFine ? "Còn tiền phạt chưa nộp."
                    : null;
                return new MyActiveItemDto(LoanMapping.ToDto(x.Item, x.Loan, today, policy.LateFeePerDay),
                    x.Loan.Status, reason is null, reason);
            })
            .ToList();

        return new MyActiveItemsDto(stats.Holding, policy.MaxBooksPerReader, stats.UnpaidFineTotal, items);
    }
}
