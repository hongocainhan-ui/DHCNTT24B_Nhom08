using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Messaging;
using UniLib.Application.Common.Results;
using UniLib.Domain.Enums;
using UniLib.Domain.Fines;

namespace UniLib.Application.Features.Circulation;

// ===== GET /circulation/lookup?barcode= — quầy trả: quét mã vạch, xem phạt dự kiến (BR-30) =====

public sealed record LookupLoanItemQuery(string Barcode) : IQuery<LookupLoanItemDto>;

public sealed record LookupLoanItemDto(
    Guid LoanItemId,
    Guid LoanId,
    string LoanCode,
    string Barcode,
    Guid BookId,
    string Title,
    decimal CoverPrice,
    LoanReaderDto Reader,
    DateOnly BorrowDate,
    DateOnly DueDate,
    int OverdueDays,
    decimal ExpectedLateFee,
    int RenewalCount);

public sealed record LoanReaderDto(Guid Id, string ReaderCode, string Name, string? Phone);

internal sealed class LookupLoanItemQueryValidator : AbstractValidator<LookupLoanItemQuery>
{
    public LookupLoanItemQueryValidator() =>
        RuleFor(x => x.Barcode).NotEmpty().WithMessage("Chưa quét mã vạch.").MaximumLength(30);
}

internal sealed class LookupLoanItemQueryHandler(
    IApplicationDbContext db, ISystemConfigProvider configs, IDateTimeProvider clock)
    : IQueryHandler<LookupLoanItemQuery, LookupLoanItemDto>
{
    public async Task<Result<LookupLoanItemDto>> Handle(LookupLoanItemQuery request, CancellationToken ct)
    {
        var barcode = request.Barcode.Trim().ToUpperInvariant();

        var item = await db.LoanItems.AsNoTracking()
            .Include(i => i.LoanRequest).ThenInclude(l => l.Reader)
            .Include(i => i.BookCopy).ThenInclude(c => c.Book)
            .FirstOrDefaultAsync(i => i.BookCopy.Barcode == barcode
                && i.ReturnDate == null
                && i.LoanRequest.Status == LoanStatus.Borrowing, ct);

        if (item is null)
        {
            var exists = await db.BookCopies.AnyAsync(c => c.Barcode == barcode, ct);
            return exists
                ? Error.BusinessRule("BR-30", $"Bản sao {barcode} hiện không có ai mượn.", "Sách không đang được mượn")
                : Error.NotFound($"Không tìm thấy bản sao có mã vạch {barcode}.");
        }

        var policy = await configs.GetLoanPolicyAsync(ct);
        var today = clock.Today;
        var reader = item.LoanRequest.Reader;

        return new LookupLoanItemDto(
            item.Id, item.LoanRequestId, item.LoanRequest.Code, item.BookCopy.Barcode,
            item.BookCopy.BookId, item.BookCopy.Book.Title, item.BookCopy.Book.CoverPrice,
            new LoanReaderDto(reader.Id, reader.ReaderCode, reader.FullName, reader.Phone),
            item.BorrowDate!.Value, item.DueDate!.Value,
            item.OverdueDays(today),
            new LateFeeStrategy(policy.LateFeePerDay).Preview(item, today),
            item.RenewalCount);
    }
}

// ===== POST /loan-items/{id}/return — xác nhận trả sách, tạo khoản phạt (UC7, UC8, đề bài R2 + R5) =====

public sealed record ReturnLoanItemCommand(Guid LoanItemId, CopyCondition Condition) : ICommand<ReturnResultDto>;

public sealed record ReturnResultDto(
    Guid LoanItemId,
    string LoanCode,
    LoanStatus LoanStatus,
    string Barcode,
    string Title,
    DateOnly DueDate,
    DateOnly ReturnDate,
    int OverdueDays,
    CopyStatus CopyStatus,
    IReadOnlyList<FineDto> Fines,
    decimal Total);

internal sealed class ReturnLoanItemCommandValidator : AbstractValidator<ReturnLoanItemCommand>
{
    public ReturnLoanItemCommandValidator()
    {
        RuleFor(x => x.LoanItemId).NotEmpty();
        RuleFor(x => x.Condition).IsInEnum()
            .NotEqual(CopyCondition.New).WithMessage("Sách trả lại không thể ở tình trạng Mới.");
    }
}

internal sealed class ReturnLoanItemCommandHandler(
    IApplicationDbContext db,
    IRowLockService locks,
    ISystemConfigProvider configs,
    IDateTimeProvider clock,
    ICurrentUser currentUser) : ICommandHandler<ReturnLoanItemCommand, ReturnResultDto>
{
    public async Task<Result<ReturnResultDto>> Handle(ReturnLoanItemCommand request, CancellationToken ct)
    {
        var copyId = await db.LoanItems.Where(i => i.Id == request.LoanItemId)
            .Select(i => (Guid?)i.BookCopyId).FirstOrDefaultAsync(ct);
        if (copyId is null)
            return Error.NotFound($"Không tìm thấy cuốn sách mượn có mã '{request.LoanItemId}'.");

        // Khóa bản sao để 2 quầy không cùng nhận trả một cuốn (tạo phạt 2 lần).
        await locks.LockCopiesByIdAsync([copyId.Value], ct);

        var loan = await db.LoanRequests
            .Include(l => l.Reader)
            .Include(l => l.Items).ThenInclude(i => i.BookCopy).ThenInclude(c => c.Book)
            .FirstAsync(l => l.Items.Any(i => i.Id == request.LoanItemId), ct);

        var today = clock.Today;
        var policy = await configs.GetLoanPolicyAsync(ct);

        // Thẻ hết hạn / bị khóa vẫn trả được và vẫn bị phạt (BR-35) → không kiểm tra thẻ.
        var fines = loan.ReturnItem(request.LoanItemId, request.Condition, today, currentUser.UserId,
            FineCalculator.FromPolicy(policy));

        foreach (var fine in fines) db.Fines.Add(fine);
        await db.SaveChangesAsync(ct);

        var item = loan.Items.Single(i => i.Id == request.LoanItemId);
        return new ReturnResultDto(
            item.Id, loan.Code, loan.Status, item.BookCopy.Barcode, item.BookCopy.Book.Title,
            item.DueDate!.Value, today, item.OverdueDays(today), item.BookCopy.Status,
            fines.Select(f => FineDto.From(f, loan.Reader, item.BookCopy.Book.Title, item.BookCopy.Barcode, loan.Code)).ToList(),
            fines.Sum(f => f.Amount));
    }
}
