using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Readers;

public sealed record ReaderCardSummaryDto(
    Guid Id,
    string CardNo,
    DateOnly IssuedAt,
    DateOnly ExpiresAt,
    CardStatus Status,
    int QrVersion,
    string? LockReason,
    int DaysRemaining);

public sealed record ReaderListItemDto(
    Guid Id,
    string ReaderCode,
    string FullName,
    string Email,
    string? Phone,
    AccountStatus AccountStatus,
    ReaderCardSummaryDto? Card,
    int HoldingBooks,
    decimal UnpaidFineTotal);

public sealed record ReaderLoanItemDto(
    Guid LoanItemId,
    string LoanCode,
    string Barcode,
    string BookTitle,
    DateOnly? BorrowDate,
    DateOnly? DueDate,
    DateOnly? ReturnDate,
    LoanStatus LoanStatus,
    bool IsOverdue);

public sealed record ReaderFineItemDto(
    Guid Id,
    FineType Type,
    int OverdueDays,
    decimal Amount,
    bool IsPaid,
    DateTime? PaidAt);

public sealed record ReaderDetailDto(
    Guid Id,
    string ReaderCode,
    string FullName,
    string Email,
    string? Phone,
    string? PhotoUrl,
    AccountStatus AccountStatus,
    ReaderCardSummaryDto? Card,
    int HoldingBooks,
    int MaxBooks,
    decimal UnpaidFineTotal,
    IReadOnlyList<ReaderLoanItemDto> Loans,
    IReadOnlyList<ReaderFineItemDto> Fines);

// ===== GET /readers?q=&cardStatus=&page=&pageSize= =====

public sealed record GetReadersQuery(string? Q, CardStatus? CardStatus)
    : PageRequest, IQuery<PagedResult<ReaderListItemDto>>;

internal sealed class GetReadersQueryHandler(
    IApplicationDbContext db,
    IDateTimeProvider clock)
    : IQueryHandler<GetReadersQuery, PagedResult<ReaderListItemDto>>
{
    public async Task<Result<PagedResult<ReaderListItemDto>>> Handle(
        GetReadersQuery request, CancellationToken cancellationToken)
    {
        var (page, size) = request.Normalize();
        var today = clock.Today;

        var query = db.Readers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim().ToLower();
            query = query.Where(r =>
                r.FullName.ToLower().Contains(q) ||
                r.ReaderCode.ToLower().Contains(q) ||
                r.Email.ToLower().Contains(q) ||
                (r.Phone != null && r.Phone.Contains(q)) ||
                r.Cards.Any(c => c.CardNo.ToLower().Contains(q)));
        }

        if (request.CardStatus is { } status)
        {
            query = status == CardStatus.Revoked
                ? query.Where(r => r.Cards.Any(c => c.Status == CardStatus.Revoked) && !r.Cards.Any(c => c.Status != CardStatus.Revoked))
                : query.Where(r => r.Cards.Any(c => c.Status == status));
        }

        var total = await query.CountAsync(cancellationToken);

        var readers = await query
            .OrderBy(r => r.ReaderCode)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new
            {
                r.Id,
                r.ReaderCode,
                r.FullName,
                r.Email,
                r.Phone,
                r.AccountStatus,
                Card = r.Cards
                    .Where(c => c.Status != CardStatus.Revoked)
                    .OrderByDescending(c => c.IssuedAt)
                    .Select(c => new
                    {
                        c.Id,
                        c.CardNo,
                        c.IssuedAt,
                        c.ExpiresAt,
                        c.Status,
                        c.QrVersion,
                        c.LockReason,
                    })
                    .FirstOrDefault(),
                Holding = r.LoanRequests
                    .Where(lr => lr.Status == LoanStatus.Borrowing || lr.Status == LoanStatus.Reserved)
                    .SelectMany(lr => lr.Items)
                    .Count(li => li.ReturnDate == null),
                UnpaidFine = r.Fines.Where(f => !f.IsPaid).Sum(f => (decimal?)f.Amount) ?? 0m,
            })
            .ToListAsync(cancellationToken);

        var items = readers.Select(r => new ReaderListItemDto(
            r.Id,
            r.ReaderCode,
            r.FullName,
            r.Email,
            r.Phone,
            r.AccountStatus,
            r.Card is null ? null : new ReaderCardSummaryDto(
                r.Card.Id,
                r.Card.CardNo,
                r.Card.IssuedAt,
                r.Card.ExpiresAt,
                r.Card.Status,
                r.Card.QrVersion,
                r.Card.LockReason,
                r.Card.ExpiresAt.DayNumber - today.DayNumber),
            r.Holding,
            r.UnpaidFine)).ToList();

        return new PagedResult<ReaderListItemDto>(items, page, size, total);
    }
}

// ===== GET /readers/{id} =====

public sealed record GetReaderByIdQuery(Guid Id) : IQuery<ReaderDetailDto>;

internal sealed class GetReaderByIdQueryHandler(
    IApplicationDbContext db,
    IDateTimeProvider clock,
    ISystemConfigProvider configs)
    : IQueryHandler<GetReaderByIdQuery, ReaderDetailDto>
{
    public async Task<Result<ReaderDetailDto>> Handle(
        GetReaderByIdQuery request, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var reader = await db.Readers.AsNoTracking()
            .Include(r => r.Cards)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (reader is null)
            return Error.NotFound($"Không tìm thấy bạn đọc có id '{request.Id}'.");

        var maxBooks = await configs.GetIntAsync(ConfigKeys.MaxBooksPerReader, cancellationToken);

        var card = reader.Cards
            .Where(c => c.Status != CardStatus.Revoked)
            .OrderByDescending(c => c.IssuedAt)
            .FirstOrDefault();

        var loanItems = await db.LoanItems.AsNoTracking()
            .Where(li => li.LoanRequest.ReaderId == reader.Id)
            .OrderByDescending(li => li.LoanRequest.CreatedAt)
            .ThenBy(li => li.BookCopy.Barcode)
            .Select(li => new
            {
                li.Id,
                LoanCode = li.LoanRequest.Code,
                li.BookCopy.Barcode,
                BookTitle = li.BookCopy.Book.Title,
                li.BorrowDate,
                li.DueDate,
                li.ReturnDate,
                LoanStatus = li.LoanRequest.Status,
            })
            .ToListAsync(cancellationToken);

        var fines = await db.Fines.AsNoTracking()
            .Where(f => f.ReaderId == reader.Id)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new ReaderFineItemDto(f.Id, f.Type, f.OverdueDays, f.Amount, f.IsPaid, f.PaidAt))
            .ToListAsync(cancellationToken);

        var holding = loanItems.Count(li =>
            li.ReturnDate == null &&
            (li.LoanStatus == LoanStatus.Borrowing || li.LoanStatus == LoanStatus.Reserved));
        var unpaidFineTotal = fines.Where(f => !f.IsPaid).Sum(f => f.Amount);

        var mappedLoans = loanItems.Select(li => new ReaderLoanItemDto(
            li.Id,
            li.LoanCode,
            li.Barcode,
            li.BookTitle,
            li.BorrowDate,
            li.DueDate,
            li.ReturnDate,
            li.LoanStatus,
            li.ReturnDate == null && li.DueDate.HasValue && li.DueDate.Value < today)).ToList();

        return new ReaderDetailDto(
            reader.Id,
            reader.ReaderCode,
            reader.FullName,
            reader.Email,
            reader.Phone,
            reader.PhotoUrl,
            reader.AccountStatus,
            card is null ? null : new ReaderCardSummaryDto(
                card.Id,
                card.CardNo,
                card.IssuedAt,
                card.ExpiresAt,
                card.Status,
                card.QrVersion,
                card.LockReason,
                card.ExpiresAt.DayNumber - today.DayNumber),
            holding,
            maxBooks,
            unpaidFineTotal,
            mappedLoans,
            fines);
    }
}

// ===== POST /readers (BR-02) =====

public sealed record CreateReaderCommand(
    string ReaderCode,
    string FullName,
    string Email,
    string? Phone,
    string? PhotoUrl,
    string? Password) : ICommand<ReaderListItemDto>;

internal sealed class CreateReaderCommandValidator : AbstractValidator<CreateReaderCommand>
{
    public CreateReaderCommandValidator()
    {
        RuleFor(x => x.ReaderCode).NotEmpty().WithMessage("Vui lòng nhập mã bạn đọc.").MaximumLength(20);
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Vui lòng nhập họ tên.").MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.PhotoUrl).MaximumLength(500);
        RuleFor(x => x.Password)
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.")
            .When(x => !string.IsNullOrEmpty(x.Password));
    }
}

internal sealed class CreateReaderCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher)
    : ICommandHandler<CreateReaderCommand, ReaderListItemDto>
{
    private const string DefaultReaderPassword = "Docgia@123";

    public async Task<Result<ReaderListItemDto>> Handle(
        CreateReaderCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var code = request.ReaderCode.Trim().ToUpperInvariant();

        if (await db.Users.AnyAsync(u => u.Email.ToLower() == email, cancellationToken))
            return Error.Conflict($"Email '{email}' đã tồn tại.");

        if (await db.Readers.AnyAsync(r => r.ReaderCode.ToUpper() == code, cancellationToken))
            return Error.Conflict($"Mã bạn đọc '{code}' đã tồn tại.");

        var password = string.IsNullOrWhiteSpace(request.Password) ? DefaultReaderPassword : request.Password;
        var reader = new Reader
        {
            ReaderCode = code,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim(),
            PasswordHash = passwordHasher.Hash(password),
            AccountStatus = AccountStatus.Active,
        };

        db.Readers.Add(reader);
        await db.SaveChangesAsync(cancellationToken);

        return new ReaderListItemDto(
            reader.Id, reader.ReaderCode, reader.FullName, reader.Email,
            reader.Phone, reader.AccountStatus, null, 0, 0m);
    }
}

// ===== PUT /readers/{id} (BR-02) =====

public sealed record UpdateReaderCommand(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    string? PhotoUrl) : ICommand<ReaderListItemDto>;

internal sealed class UpdateReaderCommandValidator : AbstractValidator<UpdateReaderCommand>
{
    public UpdateReaderCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.PhotoUrl).MaximumLength(500);
    }
}

internal sealed class UpdateReaderCommandHandler(
    IApplicationDbContext db,
    IDateTimeProvider clock)
    : ICommandHandler<UpdateReaderCommand, ReaderListItemDto>
{
    public async Task<Result<ReaderListItemDto>> Handle(
        UpdateReaderCommand request, CancellationToken cancellationToken)
    {
        var reader = await db.Readers
            .Include(r => r.Cards)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
        if (reader is null)
            return Error.NotFound($"Không tìm thấy bạn đọc có id '{request.Id}'.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Id != reader.Id && u.Email.ToLower() == email, cancellationToken))
            return Error.Conflict($"Email '{email}' đã được tài khoản khác sử dụng.");

        reader.FullName = request.FullName.Trim();
        reader.Email = email;
        reader.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        reader.PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim();

        await db.SaveChangesAsync(cancellationToken);

        var today = clock.Today;
        var card = reader.CurrentCard;
        var holding = await db.LoanItems.AsNoTracking().CountAsync(li =>
            li.LoanRequest.ReaderId == reader.Id &&
            li.ReturnDate == null &&
            (li.LoanRequest.Status == LoanStatus.Borrowing || li.LoanRequest.Status == LoanStatus.Reserved),
            cancellationToken);
        var unpaidFine = await db.Fines.AsNoTracking()
            .Where(f => f.ReaderId == reader.Id && !f.IsPaid)
            .SumAsync(f => (decimal?)f.Amount, cancellationToken) ?? 0m;

        return new ReaderListItemDto(
            reader.Id,
            reader.ReaderCode,
            reader.FullName,
            reader.Email,
            reader.Phone,
            reader.AccountStatus,
            card is null ? null : new ReaderCardSummaryDto(
                card.Id, card.CardNo, card.IssuedAt, card.ExpiresAt,
                card.Status, card.QrVersion, card.LockReason,
                card.ExpiresAt.DayNumber - today.DayNumber),
            holding,
            unpaidFine);
    }
}
