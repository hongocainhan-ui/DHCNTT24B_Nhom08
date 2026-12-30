using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Cards;

public sealed record CardDto(
    Guid Id,
    Guid ReaderId,
    string ReaderCode,
    string ReaderName,
    string CardNo,
    DateOnly IssuedAt,
    DateOnly ExpiresAt,
    CardStatus Status,
    int QrVersion,
    string? LockReason,
    int DaysRemaining,
    bool IsExpiringSoon,
    string QrToken);

public sealed record CardEventDto(
    Guid Id,
    CardAction Action,
    DateOnly? OldExpiresAt,
    DateOnly? NewExpiresAt,
    Guid? ByUserId,
    string? Note,
    DateTime CreatedAt);

public sealed record CardVerifyDto(
    bool Valid,
    Guid CardId,
    string CardNo,
    DateOnly ExpiresAt,
    CardStatus Status,
    Guid ReaderId,
    string ReaderCode,
    string FullName,
    string? PhotoUrl,
    int Holding,
    int MaxBooks,
    bool HasOverdue,
    decimal UnpaidFine);

public sealed record FilePayloadDto(byte[] Content, string ContentType, string FileName);

internal static class CardMapper
{
    public static CardDto ToDto(
        LibraryCard card,
        Reader reader,
        IQrTokenService qrTokenService,
        DateOnly today,
        int warnDays)
    {
        var daysRemaining = card.ExpiresAt.DayNumber - today.DayNumber;
        return new CardDto(
            card.Id,
            reader.Id,
            reader.ReaderCode,
            reader.FullName,
            card.CardNo,
            card.IssuedAt,
            card.ExpiresAt,
            card.Status,
            card.QrVersion,
            card.LockReason,
            daysRemaining,
            card.Status == CardStatus.Active && daysRemaining >= 0 && daysRemaining <= warnDays,
            qrTokenService.CreateToken(card));
    }

    public static string StatusLabel(CardStatus status) => status switch
    {
        CardStatus.Active => "Hoạt động",
        CardStatus.Expired => "Hết hạn",
        CardStatus.Locked => "Bị khóa",
        CardStatus.Revoked => "Đã hủy",
        _ => status.ToString(),
    };
}

// ===== POST /readers/{readerId}/card (BR-40: cấp thẻ mới) =====

public sealed record IssueCardCommand(Guid ReaderId, string? Note = null) : ICommand<CardDto>;

internal sealed class IssueCardCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : ICommandHandler<IssueCardCommand, CardDto>
{
    public async Task<Result<CardDto>> Handle(IssueCardCommand request, CancellationToken cancellationToken)
    {
        var reader = await db.Readers
            .Include(r => r.Cards)
            .FirstOrDefaultAsync(r => r.Id == request.ReaderId, cancellationToken);
        if (reader is null)
            return Error.NotFound($"Không tìm thấy bạn đọc có id '{request.ReaderId}'.");

        if (reader.CurrentCard is not null)
            return Error.BusinessRule("BR-40", "Bạn đọc đang có thẻ chưa bị hủy. Hãy gia hạn, cấp lại hoặc hủy thẻ cũ trước khi cấp mới.", "Đã có thẻ hiệu lực");

        var today = clock.Today;
        var validMonths = await configs.GetIntAsync(ConfigKeys.CardValidMonths, cancellationToken);
        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);
        var prefix = $"LC-{today.Year}-";

        var maxCardNo = await db.LibraryCards.AsNoTracking()
            .Where(c => c.CardNo.StartsWith(prefix))
            .OrderByDescending(c => c.CardNo)
            .Select(c => c.CardNo)
            .FirstOrDefaultAsync(cancellationToken);

        var nextSeq = 1;
        if (maxCardNo is not null && int.TryParse(maxCardNo[prefix.Length..], out var currentSeq))
            nextSeq = currentSeq + 1;

        var cardNo = $"{prefix}{nextSeq:D6}";
        var card = LibraryCard.Issue(reader, cardNo, today, validMonths, currentUser.UserId, request.Note);

        db.LibraryCards.Add(card);
        await db.SaveChangesAsync(cancellationToken);

        return CardMapper.ToDto(card, reader, qrTokenService, today, warnDays);
    }
}

// ===== POST /cards/{id}/renew (BR-44) =====

public sealed record RenewCardCommand(Guid CardId, string? Note = null) : ICommand<CardDto>;

internal sealed class RenewCardCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : ICommandHandler<RenewCardCommand, CardDto>
{
    public async Task<Result<CardDto>> Handle(RenewCardCommand request, CancellationToken cancellationToken)
    {
        var card = await db.LibraryCards
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.Id == request.CardId, cancellationToken);
        if (card is null)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var today = clock.Today;
        var months = await configs.GetIntAsync(ConfigKeys.CardValidMonths, cancellationToken);
        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);

        var ev = card.Renew(months, today, currentUser.UserId, request.Note);
        db.CardEvents.Add(ev);
        await db.SaveChangesAsync(cancellationToken);

        return CardMapper.ToDto(card, card.Reader, qrTokenService, today, warnDays);
    }
}

// ===== POST /cards/{id}/reissue (BR-45) =====

public sealed record ReissueCardCommand(Guid CardId, string? Note = null) : ICommand<CardDto>;

internal sealed class ReissueCardCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : ICommandHandler<ReissueCardCommand, CardDto>
{
    public async Task<Result<CardDto>> Handle(ReissueCardCommand request, CancellationToken cancellationToken)
    {
        var card = await db.LibraryCards
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.Id == request.CardId, cancellationToken);
        if (card is null)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var today = clock.Today;
        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);

        var ev = card.Reissue(currentUser.UserId, request.Note);
        db.CardEvents.Add(ev);
        await db.SaveChangesAsync(cancellationToken);

        return CardMapper.ToDto(card, card.Reader, qrTokenService, today, warnDays);
    }
}

// ===== POST /cards/{id}/lock (BR-45) =====

public sealed record LockCardCommand(Guid CardId, string Reason) : ICommand<CardDto>;

internal sealed class LockCardCommandValidator : AbstractValidator<LockCardCommand>
{
    public LockCardCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Vui lòng nhập lý do khóa thẻ.").MaximumLength(255);
    }
}

internal sealed class LockCardCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : ICommandHandler<LockCardCommand, CardDto>
{
    public async Task<Result<CardDto>> Handle(LockCardCommand request, CancellationToken cancellationToken)
    {
        var card = await db.LibraryCards
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.Id == request.CardId, cancellationToken);
        if (card is null)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var today = clock.Today;
        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);

        var ev = card.Lock(request.Reason, currentUser.UserId);
        db.CardEvents.Add(ev);
        await db.SaveChangesAsync(cancellationToken);

        return CardMapper.ToDto(card, card.Reader, qrTokenService, today, warnDays);
    }
}

// ===== POST /cards/{id}/unlock (spec 7.1) =====

public sealed record UnlockCardCommand(Guid CardId, string? Note = null) : ICommand<CardDto>;

internal sealed class UnlockCardCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : ICommandHandler<UnlockCardCommand, CardDto>
{
    public async Task<Result<CardDto>> Handle(UnlockCardCommand request, CancellationToken cancellationToken)
    {
        var card = await db.LibraryCards
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.Id == request.CardId, cancellationToken);
        if (card is null)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var today = clock.Today;
        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);

        var ev = card.Unlock(today, currentUser.UserId, request.Note);
        db.CardEvents.Add(ev);
        await db.SaveChangesAsync(cancellationToken);

        return CardMapper.ToDto(card, card.Reader, qrTokenService, today, warnDays);
    }
}

// ===== POST /cards/{id}/revoke (BR-45) =====

public sealed record RevokeCardCommand(Guid CardId, string? Note = null) : ICommand<CardDto>;

internal sealed class RevokeCardCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : ICommandHandler<RevokeCardCommand, CardDto>
{
    public async Task<Result<CardDto>> Handle(RevokeCardCommand request, CancellationToken cancellationToken)
    {
        var card = await db.LibraryCards
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.Id == request.CardId, cancellationToken);
        if (card is null)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var today = clock.Today;
        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);

        var ev = card.Revoke(currentUser.UserId, request.Note);
        db.CardEvents.Add(ev);
        await db.SaveChangesAsync(cancellationToken);

        return CardMapper.ToDto(card, card.Reader, qrTokenService, today, warnDays);
    }
}

// ===== GET /cards/{id}/events =====

public sealed record GetCardEventsQuery(Guid CardId) : IQuery<IReadOnlyList<CardEventDto>>;

internal sealed class GetCardEventsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetCardEventsQuery, IReadOnlyList<CardEventDto>>
{
    public async Task<Result<IReadOnlyList<CardEventDto>>> Handle(
        GetCardEventsQuery request, CancellationToken cancellationToken)
    {
        var exists = await db.LibraryCards.AsNoTracking().AnyAsync(c => c.Id == request.CardId, cancellationToken);
        if (!exists)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var events = await db.CardEvents.AsNoTracking()
            .Where(e => e.CardId == request.CardId)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new CardEventDto(
                e.Id, e.Action, e.OldExpiresAt, e.NewExpiresAt, e.ByUserId, e.Note, e.CreatedAt))
            .ToListAsync(cancellationToken);

        return events;
    }
}

// ===== GET /cards/{id}/print =====

public sealed record PrintCardQuery(Guid CardId) : IQuery<FilePayloadDto>;

internal sealed class PrintCardQueryHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    IQrImageGenerator qrImageGenerator,
    ICardPrinter cardPrinter)
    : IQueryHandler<PrintCardQuery, FilePayloadDto>
{
    public async Task<Result<FilePayloadDto>> Handle(PrintCardQuery request, CancellationToken cancellationToken)
    {
        var card = await db.LibraryCards.AsNoTracking()
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.Id == request.CardId, cancellationToken);
        if (card is null)
            return Error.NotFound($"Không tìm thấy thẻ có id '{request.CardId}'.");

        var token = qrTokenService.CreateToken(card);
        var qrPng = qrImageGenerator.GeneratePng(token, pixelsPerModule: 12);
        var pdfBytes = cardPrinter.PrintPdf(new CardPrintModel(
            card.CardNo,
            card.Reader.ReaderCode,
            card.Reader.FullName,
            card.Reader.Email,
            card.Reader.Phone,
            card.Reader.PhotoUrl,
            card.IssuedAt,
            card.ExpiresAt,
            CardMapper.StatusLabel(card.Status),
            qrPng));

        return new FilePayloadDto(pdfBytes, "application/pdf", $"the-thu-vien-{card.CardNo}.pdf");
    }
}

// ===== POST /cards/verify (BR-43: đủ 4 điều kiện, sai báo lý do cụ thể) =====

public sealed record VerifyCardQrCommand(string QrToken) : IQuery<CardVerifyDto>;

internal sealed class VerifyCardQrCommandValidator : AbstractValidator<VerifyCardQrCommand>
{
    public VerifyCardQrCommandValidator()
    {
        RuleFor(x => x.QrToken).NotEmpty().WithMessage("Vui lòng nhập hoặc quét mã QR thẻ bạn đọc.");
    }
}

internal sealed class VerifyCardQrCommandHandler(
    IApplicationDbContext db,
    IQrTokenService qrTokenService,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : IQueryHandler<VerifyCardQrCommand, CardVerifyDto>
{
    public async Task<Result<CardVerifyDto>> Handle(
        VerifyCardQrCommand request, CancellationToken cancellationToken)
    {
        var today = clock.Today;

        // Điều kiện 1: đúng định dạng và chữ ký HMAC hợp lệ.
        var parsed = qrTokenService.ParseAndVerifySignature(request.QrToken.Trim());
        if (!parsed.IsValid || string.IsNullOrEmpty(parsed.CardNo))
            return Error.BusinessRule("BR-43", parsed.FailureReason ?? "Mã QR không hợp lệ hoặc bị giả mạo.", "Thẻ QR không hợp lệ");

        // Điều kiện 2: thẻ tồn tại trong hệ thống.
        var card = await db.LibraryCards.AsNoTracking()
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.CardNo == parsed.CardNo, cancellationToken);
        if (card is null)
            return Error.BusinessRule("BR-43", $"Không tìm thấy thẻ có số '{parsed.CardNo}'.", "Thẻ không tồn tại");

        // Điều kiện 3: phiên bản QR phải trùng phiên bản hiện tại (chống dùng lại QR cũ sau cấp lại).
        if (parsed.QrVersion != card.QrVersion)
            return Error.BusinessRule("BR-43", "Mã QR cũ đã bị vô hiệu do thẻ đã được cấp lại. Vui lòng dùng mã QR mới nhất.", "Mã QR cũ");

        // Điều kiện 4: trạng thái Active và chưa quá ngày hết hạn.
        if (card.Status == CardStatus.Revoked)
            return Error.BusinessRule("BR-43", "Thẻ đã bị hủy vĩnh viễn. Vui lòng cấp thẻ mới.", "Thẻ đã hủy");

        if (card.Status == CardStatus.Locked)
        {
            var reason = string.IsNullOrWhiteSpace(card.LockReason) ? string.Empty : $" (lý do: {card.LockReason})";
            return Error.BusinessRule("BR-43", $"Thẻ đang bị khóa{reason}.", "Thẻ bị khóa");
        }

        if (card.Status == CardStatus.Expired || card.ExpiresAt < today)
            return Error.BusinessRule("BR-43", $"Thẻ đã hết hạn ngày {card.ExpiresAt:dd/MM/yyyy}. Vui lòng gia hạn thẻ.", "Thẻ hết hạn");

        var maxBooks = await configs.GetIntAsync(ConfigKeys.MaxBooksPerReader, cancellationToken);
        var holding = await db.LoanItems.AsNoTracking().CountAsync(li =>
            li.LoanRequest.ReaderId == card.ReaderId &&
            li.ReturnDate == null &&
            (li.LoanRequest.Status == LoanStatus.Borrowing || li.LoanRequest.Status == LoanStatus.Reserved),
            cancellationToken);

        var hasOverdue = await db.LoanItems.AsNoTracking().AnyAsync(li =>
            li.LoanRequest.ReaderId == card.ReaderId &&
            li.ReturnDate == null &&
            li.LoanRequest.Status == LoanStatus.Borrowing &&
            li.DueDate.HasValue &&
            li.DueDate.Value < today,
            cancellationToken);

        var unpaidFine = await db.Fines.AsNoTracking()
            .Where(f => f.ReaderId == card.ReaderId && !f.IsPaid)
            .SumAsync(f => (decimal?)f.Amount, cancellationToken) ?? 0m;

        return new CardVerifyDto(
            true,
            card.Id,
            card.CardNo,
            card.ExpiresAt,
            card.Status,
            card.ReaderId,
            card.Reader.ReaderCode,
            card.Reader.FullName,
            card.Reader.PhotoUrl,
            holding,
            maxBooks,
            hasOverdue,
            unpaidFine);
    }
}

// ===== GET /me/card =====

public sealed record GetMyCardQuery : IQuery<CardDto>;

internal sealed class GetMyCardQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IQrTokenService qrTokenService,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : IQueryHandler<GetMyCardQuery, CardDto>
{
    public async Task<Result<CardDto>> Handle(GetMyCardQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Error.Unauthorized("Vui lòng đăng nhập.");

        var card = await db.LibraryCards.AsNoTracking()
            .Include(c => c.Reader)
            .Where(c => c.ReaderId == userId && c.Status != CardStatus.Revoked)
            .OrderByDescending(c => c.IssuedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (card is null)
            return Error.NotFound("Bạn chưa được cấp thẻ thư viện. Vui lòng liên hệ quầy thủ thư.");

        var warnDays = await configs.GetIntAsync(ConfigKeys.CardExpiryWarnDays, cancellationToken);
        return CardMapper.ToDto(card, card.Reader, qrTokenService, clock.Today, warnDays);
    }
}

// ===== GET /me/card/qr.png =====

public sealed record GetMyCardQrPngQuery : IQuery<FilePayloadDto>;

internal sealed class GetMyCardQrPngQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IQrTokenService qrTokenService,
    IQrImageGenerator qrImageGenerator)
    : IQueryHandler<GetMyCardQrPngQuery, FilePayloadDto>
{
    public async Task<Result<FilePayloadDto>> Handle(GetMyCardQrPngQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Error.Unauthorized("Vui lòng đăng nhập.");

        var card = await db.LibraryCards.AsNoTracking()
            .Where(c => c.ReaderId == userId && c.Status != CardStatus.Revoked)
            .OrderByDescending(c => c.IssuedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (card is null)
            return Error.NotFound("Bạn chưa được cấp thẻ thư viện.");

        var token = qrTokenService.CreateToken(card);
        var png = qrImageGenerator.GeneratePng(token, pixelsPerModule: 12);
        return new FilePayloadDto(png, "image/png", $"qr-{card.CardNo}.png");
    }
}
