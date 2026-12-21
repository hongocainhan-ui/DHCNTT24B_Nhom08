using UniLib.Domain.Common;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;
using UniLib.Domain.Fines;

namespace UniLib.Domain.Entities;

/// <summary>
/// Phiếu mượn (đề bài R1). Mỗi lần thủ thư xác nhận ở quầy tạo một phiếu gồm nhiều cuốn (BR-20).
/// Phiếu chuyển Returned khi mọi cuốn đã trả (BR-33).
/// Vòng đời: (đặt trực tuyến) Reserved → Borrowing → Returned; Reserved → Cancelled / PickupExpired.
/// </summary>
public class LoanRequest : BaseEntity
{
    /// <summary>Dạng LN-2026-000123.</summary>
    public string Code { get; set; } = null!;

    public Guid ReaderId { get; set; }
    public Reader Reader { get; set; } = null!;
    /// <summary>Thẻ đã quét khi mượn (truy vết).</summary>
    public Guid? CardId { get; set; }
    public LibraryCard? Card { get; set; }

    public LoanChannel Channel { get; set; } = LoanChannel.Counter;
    public LoanStatus Status { get; set; } = LoanStatus.Borrowing;
    /// <summary>Thủ thư lập phiếu; null nếu bạn đọc tự đặt trực tuyến.</summary>
    public Guid? CreatedById { get; set; }

    /// <summary>Nên có — hạn đến nhận sách đặt trước (BR-25).</summary>
    public DateTime? PickupDeadline { get; set; }
    /// <summary>Nên có — hạn bạn đọc tự hủy đặt mượn (BR-24).</summary>
    public DateTime? CancelDeadline { get; set; }

    public ICollection<LoanItem> Items { get; set; } = new List<LoanItem>();

    /// <summary>Số cuốn trong phiếu chưa trả (tính vào "đang giữ x/5", gồm cả cuốn đang giữ chỗ).</summary>
    public int ActiveItemCount => Items.Count(i => !i.IsReturned);

    // ======================= Mượn tại quầy (luồng chính) =======================

    /// <summary>Lập phiếu mượn tại quầy (BR-20). Thêm sách bằng <see cref="AddItem"/>.</summary>
    public static LoanRequest CreateAtCounter(string code, Guid readerId, Guid? cardId, Guid? createdById)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new LoanRequest
        {
            Code = code,
            ReaderId = readerId,
            CardId = cardId,
            CreatedById = createdById,
            Channel = LoanChannel.Counter,
            Status = LoanStatus.Borrowing,
        };
    }

    /// <summary>
    /// Thêm một cuốn vào phiếu đang mượn (BR-22, BR-23): bản sao phải Sẵn sàng, không trùng đầu sách
    /// trong cùng phiếu. Hạn mức 5 cuốn (BR-21) kiểm tra trước bằng <see cref="Reader.CanBorrow"/>;
    /// việc "không mượn 2 bản cùng đầu sách" với các phiếu khác do handler truy vấn CSDL.
    /// </summary>
    public LoanItem AddItem(BookCopy copy, DateOnly today, int loanDays)
    {
        if (Status != LoanStatus.Borrowing)
            throw new BusinessRuleException("BR-20", "Chỉ thêm sách vào phiếu đang mượn.");

        var item = NewItem(copy);
        item.StartBorrowing(today, loanDays);
        MoveCopy(copy, CopyStatus.Borrowed);
        return item;
    }

    // ======================= Trả sách =======================

    /// <summary>
    /// Trả một cuốn (UC7, BR-30 → BR-35): ghi ngày trả, tính phạt, cập nhật bản sao, đóng phiếu nếu trả hết.
    /// Thẻ hết hạn / bị khóa vẫn trả được (BR-35) nên ở đây không kiểm tra thẻ.
    /// </summary>
    /// <returns>Các khoản phạt mới tạo (rỗng nếu trả đúng hạn và sách nguyên vẹn).</returns>
    public IReadOnlyList<Fine> ReturnItem(Guid loanItemId, CopyCondition condition, DateOnly returnDate,
        Guid? receivedById, FineCalculator fineCalculator)
    {
        var item = Items.FirstOrDefault(i => i.Id == loanItemId)
            ?? throw new NotFoundException(nameof(LoanItem), loanItemId);
        if (item.IsReturned)
            throw new BusinessRuleException("BR-33", "Cuốn sách này đã được trả trước đó.", "Sách đã trả");
        if (Status != LoanStatus.Borrowing)
            throw new BusinessRuleException("BR-33", "Phiếu này không ở trạng thái đang mượn.", "Không trả được sách");
        var copy = item.BookCopy
            ?? throw new InvalidOperationException("Cần nạp LoanItem.BookCopy (kèm Book) trước khi trả sách.");

        item.MarkReturned(returnDate, condition, receivedById);

        var fines = fineCalculator.CalculateAll(item, copy, condition, returnDate);
        foreach (var fine in fines)
            item.Fines.Add(fine);

        // BR-33: sách hư nặng / mất → loại khỏi lưu thông, còn lại về kệ.
        copy.Condition = condition;
        MoveCopy(copy, condition is CopyCondition.HeavyDamage or CopyCondition.Lost
            ? CopyStatus.Withdrawn
            : CopyStatus.Available);

        if (Items.All(i => i.IsReturned))
            Status = LoanStatus.Returned;

        return fines;
    }

    // ======================= Đặt mượn trực tuyến (Nên có) =======================

    /// <summary>
    /// Bạn đọc tự đặt mượn trên web (BR-24): phiếu Chờ nhận, hủy được đến <paramref name="cancelDeadline"/>,
    /// phải đến nhận trước <paramref name="pickupDeadline"/> (BR-25). Thêm sách bằng <see cref="AddReservedItem"/>.
    /// </summary>
    public static LoanRequest CreateOnline(string code, Guid readerId, Guid? cardId,
        DateTime cancelDeadline, DateTime pickupDeadline)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new LoanRequest
        {
            Code = code,
            ReaderId = readerId,
            CardId = cardId,
            Channel = LoanChannel.Online,
            Status = LoanStatus.Reserved,
            CancelDeadline = cancelDeadline,
            PickupDeadline = pickupDeadline,
        };
    }

    /// <summary>Giữ chỗ một bản sao cho phiếu đặt trước: bản sao Sẵn sàng → Đang giữ chỗ (BR-24).</summary>
    public LoanItem AddReservedItem(BookCopy copy)
    {
        if (Status != LoanStatus.Reserved)
            throw new BusinessRuleException("BR-24", "Chỉ giữ chỗ sách cho phiếu đang chờ nhận.");

        var item = NewItem(copy);
        MoveCopy(copy, CopyStatus.OnHold);
        return item;
    }

    /// <summary>Bạn đọc tự hủy phiếu đặt trước, chỉ trong thời hạn được hủy (BR-24).</summary>
    public void Cancel(DateTime nowUtc)
    {
        if (Status != LoanStatus.Reserved)
            throw new BusinessRuleException("BR-24", "Chỉ hủy được phiếu đang chờ nhận.", "Không hủy được phiếu");
        if (CancelDeadline is { } deadline && nowUtc > deadline)
            throw new BusinessRuleException("BR-24", "Đã quá thời gian được tự hủy phiếu đặt mượn.", "Không hủy được phiếu");

        ReleaseHeldCopies();
        Status = LoanStatus.Cancelled;
    }

    /// <summary>Quá hạn đến nhận (BR-25): phiếu → Quá hạn lấy, bản sao về Sẵn sàng. Trả về false nếu chưa quá hạn.</summary>
    public bool ExpirePickup(DateTime nowUtc)
    {
        if (Status != LoanStatus.Reserved || PickupDeadline is not { } deadline || nowUtc <= deadline)
            return false;

        ReleaseHeldCopies();
        Status = LoanStatus.PickupExpired;
        return true;
    }

    /// <summary>Thủ thư giao sách đặt trước (BR-26): phiếu → Đang mượn, hạn trả tính từ hôm giao.</summary>
    public void Handover(DateOnly today, int loanDays, Guid? handedOverById)
    {
        if (Status != LoanStatus.Reserved)
            throw new BusinessRuleException("BR-26", "Chỉ giao sách cho phiếu đang chờ nhận.", "Không giao được sách");

        foreach (var item in Items)
        {
            var copy = item.BookCopy
                ?? throw new InvalidOperationException("Cần nạp LoanItem.BookCopy (kèm Book) trước khi giao sách.");
            item.StartBorrowing(today, loanDays);
            MoveCopy(copy, CopyStatus.Borrowed);
        }

        CreatedById ??= handedOverById;
        Status = LoanStatus.Borrowing;
    }

    // ======================= Nội bộ =======================

    private LoanItem NewItem(BookCopy copy)
    {
        if (copy.Status != CopyStatus.Available)
            throw new BusinessRuleException("BR-22", $"Bản sao {copy.Barcode} không ở trạng thái Sẵn sàng.", "Bản sao không sẵn sàng");
        if (Items.Any(i => !i.IsReturned && i.BookCopy?.BookId == copy.BookId))
            throw new BusinessRuleException("BR-22", "Không được mượn 2 bản của cùng một đầu sách.", "Trùng đầu sách");

        var item = new LoanItem
        {
            LoanRequestId = Id,
            LoanRequest = this,
            BookCopyId = copy.Id,
            BookCopy = copy,
        };
        Items.Add(item);
        return item;
    }

    private void ReleaseHeldCopies()
    {
        foreach (var copy in Items.Select(i => i.BookCopy))
        {
            if (copy is null)
                throw new InvalidOperationException("Cần nạp LoanItem.BookCopy (kèm Book) trước khi nhả bản sao.");
            if (copy.Status == CopyStatus.OnHold)
                MoveCopy(copy, CopyStatus.Available);
        }
    }

    /// <summary>
    /// Đổi trạng thái bản sao và cập nhật luôn số đếm trên đầu sách trong cùng transaction (BR-13).
    /// TODO (khi Diễm My viết BookCopy.Checkout() / Return() / Hold()): chuyển logic này vào BookCopy.
    /// </summary>
    private static void MoveCopy(BookCopy copy, CopyStatus to)
    {
        var book = copy.Book
            ?? throw new InvalidOperationException("Cần nạp BookCopy.Book để cập nhật số đếm của đầu sách (BR-13).");
        var from = copy.Status;
        if (from == to) return;

        AdjustCount(book, from, -1);
        AdjustCount(book, to, +1);
        if (to == CopyStatus.Borrowed) book.BorrowCount++;

        copy.Status = to;
    }

    private static void AdjustCount(Book book, CopyStatus status, int delta)
    {
        switch (status)
        {
            case CopyStatus.Available: book.AvailableQty += delta; break;
            case CopyStatus.Borrowed: book.BorrowedQty += delta; break;
            case CopyStatus.Withdrawn:
                // TotalQty không tính bản đã thanh lý (giống DbSeeder).
                book.WithdrawnQty += delta;
                book.TotalQty -= delta;
                break;
            case CopyStatus.OnHold: break; // không có cột riêng; AvailableQty đã giảm khi giữ chỗ
        }
    }
}
