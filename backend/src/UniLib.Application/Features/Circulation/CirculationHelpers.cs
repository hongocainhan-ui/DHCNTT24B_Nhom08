using Microsoft.EntityFrameworkCore;
using UniLib.Application.Common.Interfaces;
using UniLib.Application.Common.Results;
using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Application.Features.Circulation;

/// <summary>Số liệu mượn của một bạn đọc, dùng cho <see cref="Reader.CanBorrow"/> và màn hình "đang giữ x/5".</summary>
public sealed record ReaderBorrowStats(int Holding, bool HasOverdue, decimal UnpaidFineTotal)
{
    public bool HasUnpaidFine => UnpaidFineTotal > 0;
}

public static class CirculationQueries
{
    /// <summary>
    /// Đang giữ = số cuốn chưa trả của phiếu Đang mượn + Chờ nhận (BR-21, spec mục 11):
    /// <c>SELECT count(*) FROM loan_items li JOIN loan_requests lr ... WHERE li.return_date IS NULL
    /// AND lr.status IN ('Borrowing','Reserved')</c>.
    /// </summary>
    public static async Task<ReaderBorrowStats> GetBorrowStatsAsync(this IApplicationDbContext db, Guid readerId,
        DateOnly today, CancellationToken ct = default)
    {
        var active = db.LoanItems.Where(i => i.LoanRequest.ReaderId == readerId
            && i.ReturnDate == null
            && (i.LoanRequest.Status == LoanStatus.Borrowing || i.LoanRequest.Status == LoanStatus.Reserved));

        var holding = await active.CountAsync(ct);
        var hasOverdue = await active.AnyAsync(i => i.LoanRequest.Status == LoanStatus.Borrowing
            && i.DueDate != null && i.DueDate < today, ct);
        var unpaid = await db.Fines.Where(f => f.ReaderId == readerId && !f.IsPaid)
            .SumAsync(f => (decimal?)f.Amount, ct) ?? 0m;

        return new ReaderBorrowStats(holding, hasOverdue, unpaid);
    }

    /// <summary>Các đầu sách bạn đọc đang mượn / giữ chỗ (để chặn mượn 2 bản cùng đầu sách — BR-22).</summary>
    public static Task<List<Guid>> GetHeldBookIdsAsync(this IApplicationDbContext db, Guid readerId,
        CancellationToken ct = default) =>
        db.LoanItems
            .Where(i => i.LoanRequest.ReaderId == readerId && i.ReturnDate == null
                && (i.LoanRequest.Status == LoanStatus.Borrowing || i.LoanRequest.Status == LoanStatus.Reserved))
            .Select(i => i.BookCopy.BookId)
            .Distinct()
            .ToListAsync(ct);

    /// <summary>Thẻ đang dùng của bạn đọc (thẻ chưa hủy mới nhất; mỗi người tối đa 1 thẻ hiệu lực — BR-40).</summary>
    public static Task<LibraryCard?> GetCurrentCardAsync(this IApplicationDbContext db, Guid readerId,
        CancellationToken ct = default) =>
        db.LibraryCards
            .Where(c => c.ReaderId == readerId && c.Status != CardStatus.Revoked)
            .OrderByDescending(c => c.IssuedAt)
            .FirstOrDefaultAsync(ct);
}

/// <summary>Sinh số phiếu mượn dạng LN-2026-000123, đánh lại từ 1 mỗi năm.</summary>
public static class LoanCodes
{
    public static async Task<string> NextAsync(IApplicationDbContext db, IRowLockService locks, int year,
        CancellationToken ct = default)
    {
        // Khóa theo tên để 2 quầy cùng lập phiếu không lấy trùng số.
        await locks.LockNamedAsync("loan-code", ct);

        var prefix = $"LN-{year}-";
        var last = await db.LoanRequests
            .Where(l => l.Code.StartsWith(prefix))
            .OrderByDescending(l => l.Code)
            .Select(l => l.Code)
            .FirstOrDefaultAsync(ct);

        var next = last is null ? 1 : int.Parse(last[prefix.Length..]) + 1;
        return $"{prefix}{next:D6}";
    }
}

/// <summary>
/// Từ token QR quét ở quầy → thẻ hợp lệ trong CSDL (BR-43): chữ ký đúng · thẻ tồn tại · đúng phiên bản ·
/// thẻ Hoạt động và còn hạn. Sai điều kiện nào báo đúng lý do đó (QR giả, QR cũ, thẻ hết hạn, thẻ bị khóa).
/// Kim Ngân dùng lại được cho POST /cards/verify.
/// </summary>
public static class QrCardResolver
{
    private const string Title = "Thẻ không hợp lệ";

    public static async Task<Result<LibraryCard>> ResolveAsync(IApplicationDbContext db, IQrTokenService qr,
        string qrToken, DateOnly today, bool requireUsable, CancellationToken ct = default)
    {
        var payload = qr.Read(qrToken.Trim());
        if (payload is null)
            return Error.BusinessRule("BR-43", "Mã QR không hợp lệ (QR giả hoặc sai định dạng).", Title);

        var card = await db.LibraryCards
            .Include(c => c.Reader)
            .FirstOrDefaultAsync(c => c.CardNo == payload.CardNo, ct);
        if (card is null)
            return Error.BusinessRule("BR-43", "Không tìm thấy thẻ trong hệ thống (QR giả).", Title);
        if (payload.Version != card.QrVersion)
            return Error.BusinessRule("BR-43", "Mã QR cũ đã bị vô hiệu do thẻ được cấp lại. Hãy dùng QR mới.", Title);

        if (!requireUsable) return card;

        return card.Status switch
        {
            CardStatus.Locked => Error.BusinessRule("BR-43",
                $"Thẻ đang bị khóa{(card.LockReason is null ? "" : $": {card.LockReason}")}.", Title),
            CardStatus.Revoked => Error.BusinessRule("BR-43", "Thẻ đã bị hủy, cần cấp thẻ mới.", Title),
            CardStatus.Expired => Error.BusinessRule("BR-43", $"Thẻ đã hết hạn ngày {card.ExpiresAt:dd/MM/yyyy}.", Title),
            _ when today > card.ExpiresAt || today > payload.ExpiresAt => Error.BusinessRule("BR-43",
                $"Thẻ đã hết hạn ngày {card.ExpiresAt:dd/MM/yyyy}.", Title),
            _ => card,
        };
    }
}
