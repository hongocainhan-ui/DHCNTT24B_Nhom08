using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;

namespace UniLib.Application.Features.Circulation;

// ===== POST /circulation/checkout — mượn tại quầy (UC5, đề bài R1 + R4) =====

/// <summary>Thủ thư quét QR thẻ bạn đọc + mã vạch các cuốn rồi bấm "Xác nhận mượn".</summary>
public sealed record CheckoutCommand(string QrToken, IReadOnlyList<string> Barcodes) : ICommand<CheckoutResultDto>;

public sealed record CheckoutResultDto(
    Guid LoanId, string LoanCode, ReaderHoldingDto Reader, IReadOnlyList<CheckoutItemDto> Items);

public sealed record ReaderHoldingDto(Guid Id, string ReaderCode, string Name, int Holding, int Max);

public sealed record CheckoutItemDto(Guid LoanItemId, string Barcode, string Title, DateOnly BorrowDate, DateOnly DueDate);

internal sealed class CheckoutCommandValidator : AbstractValidator<CheckoutCommand>
{
    public CheckoutCommandValidator()
    {
        RuleFor(x => x.QrToken).NotEmpty().WithMessage("Chưa quét mã QR thẻ bạn đọc.");
        RuleFor(x => x.Barcodes).NotEmpty().WithMessage("Chưa quét cuốn sách nào.");
        RuleFor(x => x.Barcodes.Count).LessThanOrEqualTo(20).WithMessage("Quá nhiều mã vạch trong một lần mượn.");
        RuleForEach(x => x.Barcodes).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Barcodes)
            .Must(b => b.Select(x => x.Trim().ToUpperInvariant()).Distinct().Count() == b.Count)
            .WithMessage("Có mã vạch bị quét trùng.");
    }
}

internal sealed class CheckoutCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qr,
    IRowLockService locks,
    ISystemConfigProvider configs,
    IDateTimeProvider clock,
    ICurrentUser currentUser) : ICommandHandler<CheckoutCommand, CheckoutResultDto>
{
    public async Task<Result<CheckoutResultDto>> Handle(CheckoutCommand request, CancellationToken ct)
    {
        var today = clock.Today;

        // 1. Xác thực thẻ từ QR (BR-43).
        var cardResult = await QrCardResolver.ResolveAsync(db, qr, request.QrToken, today, requireUsable: true, ct);
        if (cardResult.IsFailure) return cardResult.Error!;
        var card = cardResult.Value;
        var reader = card.Reader;

        // 2. Khóa dòng: bạn đọc trước, rồi các bản sao — 2 quầy cùng lúc không thể vượt 5 cuốn.
        var barcodes = request.Barcodes.Select(b => b.Trim().ToUpperInvariant()).ToList();
        await locks.LockReaderAsync(reader.Id, ct);
        await locks.LockCopiesByBarcodeAsync(barcodes, ct);

        // 3. Kiểm tra điều kiện mượn (BR-21, BR-22) — đọc số liệu SAU khi khóa nên luôn mới nhất.
        var policy = await configs.GetLoanPolicyAsync(ct);
        var stats = await db.GetBorrowStatsAsync(reader.Id, today, ct);
        var check = reader.CanBorrow(card, stats.Holding, barcodes.Count, stats.HasOverdue, stats.HasUnpaidFine,
            today, policy.MaxBooksPerReader);
        if (!check.IsAllowed)
            return Error.BusinessRule(check.Code!, check.Message!, "Không đủ điều kiện mượn sách");

        // 4. Nạp bản sao (kèm đầu sách để cập nhật số đếm BR-13).
        var copies = await db.BookCopies
            .Include(c => c.Book)
            .Where(c => barcodes.Contains(c.Barcode))
            .ToListAsync(ct);
        var missing = barcodes.Except(copies.Select(c => c.Barcode), StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Count > 0)
            return Error.NotFound($"Không tìm thấy bản sao có mã vạch: {string.Join(", ", missing)}.");

        // 5. Không mượn 2 bản của cùng đầu sách, kể cả với các phiếu khác đang mượn (BR-22).
        var heldBookIds = await db.GetHeldBookIdsAsync(reader.Id, ct);
        var duplicated = copies.FirstOrDefault(c => heldBookIds.Contains(c.BookId));
        if (duplicated is not null)
            return Error.BusinessRule("BR-22",
                $"Bạn đọc đang mượn một bản khác của \"{duplicated.Book.Title}\".", "Trùng đầu sách");

        // 6. Lập phiếu: mỗi cuốn hạn trả = hôm nay + 14 ngày (BR-23), bản sao → Đang mượn.
        var code = await LoanCodes.NextAsync(db, locks, today.Year, ct);
        var loan = LoanRequest.CreateAtCounter(code, reader.Id, card.Id, currentUser.UserId);
        foreach (var barcode in barcodes)
            loan.AddItem(copies.Single(c => c.Barcode == barcode), today, policy.LoanDays);

        db.LoanRequests.Add(loan);
        await db.SaveChangesAsync(ct);

        return new CheckoutResultDto(
            loan.Id,
            loan.Code,
            new ReaderHoldingDto(reader.Id, reader.ReaderCode, reader.FullName,
                stats.Holding + loan.Items.Count, policy.MaxBooksPerReader),
            loan.Items.Select(i => new CheckoutItemDto(
                i.Id, i.BookCopy.Barcode, i.BookCopy.Book.Title, i.BorrowDate!.Value, i.DueDate!.Value)).ToList());
    }
}
