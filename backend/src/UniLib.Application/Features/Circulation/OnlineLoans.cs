using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Circulation;

// Phần "Nên có": đặt mượn trực tuyến (BR-24 → BR-26), gia hạn sách (BR-50, BR-51) và 2 job định kỳ.

internal static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    /// <summary>Thời điểm UTC ứng với 0 giờ (giờ Việt Nam) của ngày hôm sau <paramref name="date"/>.</summary>
    public static DateTime EndOfDayUtc(DateOnly date) =>
        DateTime.SpecifyKind(date.AddDays(1).ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc);
}

// ===== POST /loans — bạn đọc đặt mượn trên web (BR-24) =====

/// <param name="BookIds">Các đầu sách muốn mượn; hệ thống tự chọn một bản sao Sẵn sàng của mỗi đầu sách.</param>
/// <param name="PickupDate">Ngày hẹn đến nhận (hôm nay đến 3 ngày tới); bỏ trống = hôm nay.</param>
public sealed record ReserveLoanCommand(Guid ReaderId, IReadOnlyList<Guid> BookIds, DateOnly? PickupDate)
    : ICommand<LoanDetailDto>;

internal sealed class ReserveLoanCommandValidator : AbstractValidator<ReserveLoanCommand>
{
    public ReserveLoanCommandValidator()
    {
        RuleFor(x => x.BookIds).NotEmpty().WithMessage("Chưa chọn sách nào.");
        RuleFor(x => x.BookIds).Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Không được đặt 2 bản của cùng một đầu sách.");
    }
}

internal sealed class ReserveLoanCommandHandler(
    IApplicationDbContext db,
    IRowLockService locks,
    ISystemConfigProvider configs,
    IDateTimeProvider clock) : ICommandHandler<ReserveLoanCommand, LoanDetailDto>
{
    public async Task<Result<LoanDetailDto>> Handle(ReserveLoanCommand request, CancellationToken ct)
    {
        var today = clock.Today;
        var pickupDate = request.PickupDate ?? today;
        if (pickupDate < today || pickupDate > today.AddDays(3))
            return Error.Validation("Ngày hẹn nhận phải từ hôm nay đến 3 ngày tới.");

        var reader = await db.Readers.FirstOrDefaultAsync(r => r.Id == request.ReaderId, ct);
        if (reader is null) return Error.Forbidden("Chỉ bạn đọc mới đặt mượn được.");

        await locks.LockReaderAsync(reader.Id, ct);

        // Cùng điều kiện như mượn tại quầy (BR-21, BR-22), thẻ lấy theo bạn đọc thay vì quét QR.
        var policy = await configs.GetLoanPolicyAsync(ct);
        var card = await db.GetCurrentCardAsync(reader.Id, ct);
        var stats = await db.GetBorrowStatsAsync(reader.Id, today, ct);
        var check = reader.CanBorrow(card, stats.Holding, request.BookIds.Count, stats.HasOverdue,
            stats.HasUnpaidFine, today, policy.MaxBooksPerReader);
        if (!check.IsAllowed)
            return Error.BusinessRule(check.Code!, check.Message!, "Không đủ điều kiện đặt mượn");

        var heldBookIds = await db.GetHeldBookIdsAsync(reader.Id, ct);
        if (request.BookIds.Any(heldBookIds.Contains))
            return Error.BusinessRule("BR-22", "Bạn đang mượn hoặc đã đặt một bản của đầu sách này.", "Trùng đầu sách");

        // Mỗi đầu sách: khóa một bản Sẵn sàng (bỏ qua bản quầy khác đang khóa).
        var copyIds = new List<Guid>();
        foreach (var bookId in request.BookIds)
        {
            var copyId = await locks.LockAvailableCopyAsync(bookId, ct);
            if (copyId is null)
            {
                var title = await db.Books.Where(b => b.Id == bookId).Select(b => b.Title).FirstOrDefaultAsync(ct);
                return title is null
                    ? Error.NotFound($"Không tìm thấy đầu sách có mã '{bookId}'.")
                    : Error.BusinessRule("BR-24", $"\"{title}\" hiện không còn bản sẵn sàng để đặt.", "Hết sách");
            }
            copyIds.Add(copyId.Value);
        }

        var copies = await db.BookCopies.Include(c => c.Book).Where(c => copyIds.Contains(c.Id)).ToListAsync(ct);

        var now = clock.UtcNow;
        var code = await LoanCodes.NextAsync(db, locks, today.Year, ct);
        var loan = LoanRequest.CreateOnline(code, reader.Id, card!.Id,
            cancelDeadline: now.AddHours(policy.CancelWindowHours),
            pickupDeadline: VietnamTime.EndOfDayUtc(pickupDate).AddHours(policy.PickupGraceHours));
        foreach (var copy in copies) loan.AddReservedItem(copy);
        loan.Reader = reader;

        db.LoanRequests.Add(loan);
        await db.SaveChangesAsync(ct);

        return LoanMapping.ToDetail(loan, today, policy.LateFeePerDay);
    }
}

// ===== PATCH /loans/{id}/cancel — bạn đọc tự hủy trong 3 giờ (BR-24) =====

public sealed record CancelLoanCommand(Guid LoanId, Guid ReaderId) : ICommand<LoanDetailDto>;

internal sealed class CancelLoanCommandHandler(IApplicationDbContext db, ISystemConfigProvider configs, IDateTimeProvider clock)
    : ICommandHandler<CancelLoanCommand, LoanDetailDto>
{
    public async Task<Result<LoanDetailDto>> Handle(CancelLoanCommand request, CancellationToken ct)
    {
        var loan = await db.LoanRequests.WithDetails()
            .FirstOrDefaultAsync(l => l.Id == request.LoanId && l.ReaderId == request.ReaderId, ct);
        if (loan is null) return Error.NotFound($"Không tìm thấy phiếu đặt mượn có mã '{request.LoanId}'.");

        loan.Cancel(clock.UtcNow);
        await db.SaveChangesAsync(ct);

        var policy = await configs.GetLoanPolicyAsync(ct);
        return LoanMapping.ToDetail(loan, clock.Today, policy.LateFeePerDay);
    }
}

// ===== POST /loans/{id}/handover — thủ thư giao sách đặt trước (BR-26) =====

public sealed record HandoverLoanCommand(Guid LoanId, string QrToken) : ICommand<LoanDetailDto>;

internal sealed class HandoverLoanCommandValidator : AbstractValidator<HandoverLoanCommand>
{
    public HandoverLoanCommandValidator() => RuleFor(x => x.QrToken).NotEmpty().WithMessage("Chưa quét mã QR thẻ bạn đọc.");
}

internal sealed class HandoverLoanCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qr,
    ISystemConfigProvider configs,
    IDateTimeProvider clock,
    ICurrentUser currentUser) : ICommandHandler<HandoverLoanCommand, LoanDetailDto>
{
    public async Task<Result<LoanDetailDto>> Handle(HandoverLoanCommand request, CancellationToken ct)
    {
        var today = clock.Today;
        var cardResult = await QrCardResolver.ResolveAsync(db, qr, request.QrToken, today, requireUsable: true, ct);
        if (cardResult.IsFailure) return cardResult.Error!;

        var loan = await db.LoanRequests.WithDetails().FirstOrDefaultAsync(l => l.Id == request.LoanId, ct);
        if (loan is null) return Error.NotFound($"Không tìm thấy phiếu đặt mượn có mã '{request.LoanId}'.");
        if (loan.ReaderId != cardResult.Value.ReaderId)
            return Error.BusinessRule("BR-26", "Thẻ vừa quét không phải của người đặt phiếu này.", "Sai bạn đọc");

        // Quá giờ giữ sách mà PickupExpiryJob chưa kịp chạy → không giao (BR-25); job sẽ trả sách về kệ.
        if (loan.Status == LoanStatus.Reserved && loan.PickupDeadline < clock.UtcNow)
            return Error.BusinessRule("BR-25", "Phiếu đặt đã quá hạn đến nhận.", "Quá hạn lấy sách");

        var policy = await configs.GetLoanPolicyAsync(ct);
        loan.CardId = cardResult.Value.Id;
        loan.Handover(today, policy.LoanDays, currentUser.UserId);
        await db.SaveChangesAsync(ct);

        return LoanMapping.ToDetail(loan, today, policy.LateFeePerDay);
    }
}

// ===== POST /loan-items/{id}/renew — bạn đọc tự gia hạn (BR-50, BR-51) =====

public sealed record RenewLoanItemCommand(Guid LoanItemId, Guid ReaderId) : ICommand<LoanItemDto>;

internal sealed class RenewLoanItemCommandHandler(IApplicationDbContext db, ISystemConfigProvider configs, IDateTimeProvider clock)
    : ICommandHandler<RenewLoanItemCommand, LoanItemDto>
{
    public async Task<Result<LoanItemDto>> Handle(RenewLoanItemCommand request, CancellationToken ct)
    {
        var loan = await db.LoanRequests.WithDetails()
            .FirstOrDefaultAsync(l => l.ReaderId == request.ReaderId && l.Items.Any(i => i.Id == request.LoanItemId), ct);
        if (loan is null) return Error.NotFound($"Không tìm thấy sách đang mượn có mã '{request.LoanItemId}'.");
        if (loan.Status != LoanStatus.Borrowing)
            return Error.BusinessRule("BR-50", "Chỉ gia hạn được sách đang mượn.", "Không gia hạn được");

        var today = clock.Today;
        var card = await db.GetCurrentCardAsync(request.ReaderId, ct);
        if (card is null || !card.IsUsable(today))
            return Error.BusinessRule("BR-51", "Thẻ không hợp lệ hoặc đã hết hạn, không gia hạn được.", "Không gia hạn được");
        var stats = await db.GetBorrowStatsAsync(request.ReaderId, today, ct);
        if (stats.HasUnpaidFine)
            return Error.BusinessRule("BR-51", "Bạn còn tiền phạt chưa nộp, không gia hạn được.", "Không gia hạn được");

        var policy = await configs.GetLoanPolicyAsync(ct);
        var item = loan.Items.Single(i => i.Id == request.LoanItemId);
        item.Renew(today, policy.RenewDays, policy.MaxRenewals);
        await db.SaveChangesAsync(ct);

        return LoanMapping.ToDto(item, loan, today, policy.LateFeePerDay);
    }
}

// ===== Job PickupExpiryJob (30 phút / lần): phiếu đặt quá hạn lấy → PickupExpired (BR-25) =====

public sealed record ExpirePickupsCommand : ICommand<int>;

internal sealed class ExpirePickupsCommandHandler(IApplicationDbContext db, IDateTimeProvider clock,
    ILogger<ExpirePickupsCommandHandler> logger) : ICommandHandler<ExpirePickupsCommand, int>
{
    public async Task<Result<int>> Handle(ExpirePickupsCommand request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var loans = await db.LoanRequests.WithDetails()
            .Where(l => l.Status == LoanStatus.Reserved && l.PickupDeadline < now)
            .ToListAsync(ct);

        var expired = loans.Count(l => l.ExpirePickup(now));
        await db.SaveChangesAsync(ct);

        if (expired > 0) logger.LogInformation("PickupExpiryJob: {Count} phiếu đặt trước quá hạn lấy", expired);
        return expired;
    }
}

// ===== Job DueReminderJob (08:00 hằng ngày): nhắc sách sắp đến hạn / quá hạn =====

public sealed record DueReminderDto(int DueSoonCount, int OverdueCount);

public sealed record RunDueReminderQuery(int DaysBefore = 2) : IQuery<DueReminderDto>;

/// <summary>
/// Hiện chỉ ghi log. Khi Kim Ngân làm xong thông báo web + email (Nên có), gửi thông báo cho từng bạn đọc ở đây.
/// </summary>
internal sealed class RunDueReminderQueryHandler(IApplicationDbContext db, IDateTimeProvider clock,
    ILogger<RunDueReminderQueryHandler> logger) : IQueryHandler<RunDueReminderQuery, DueReminderDto>
{
    public async Task<Result<DueReminderDto>> Handle(RunDueReminderQuery request, CancellationToken ct)
    {
        var today = clock.Today;
        var dueDay = today.AddDays(request.DaysBefore);
        var active = db.LoanItems.AsNoTracking()
            .Where(i => i.ReturnDate == null && i.LoanRequest.Status == LoanStatus.Borrowing);

        var dueSoon = await active.Where(i => i.DueDate == dueDay)
            .Select(i => new { i.LoanRequest.Reader.ReaderCode, i.BookCopy.Book.Title, i.DueDate })
            .ToListAsync(ct);
        var overdue = await active.CountAsync(i => i.DueDate < today, ct);

        foreach (var x in dueSoon)
            logger.LogInformation("Nhắc hạn trả: {Reader} — \"{Title}\" hạn {DueDate}", x.ReaderCode, x.Title, x.DueDate);
        logger.LogInformation("DueReminderJob: {DueSoon} cuốn sắp đến hạn, {Overdue} cuốn quá hạn", dueSoon.Count, overdue);

        return new DueReminderDto(dueSoon.Count, overdue);
    }
}
