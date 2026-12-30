using UniLib.Domain.CardStates;
using UniLib.Domain.Common;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

namespace UniLib.Domain.Entities;

/// <summary>
/// Thẻ bạn đọc QR có thời hạn (đề bài R6, BR-40 → BR-46).
/// Áp dụng State pattern (ICardState) cho toàn bộ chuyển trạng thái thẻ.
/// Mã QR không lưu trong CSDL: nó được tạo lại từ CardNo + QrVersion + ExpiresAt và ký HMAC-SHA256 (BR-42).
/// </summary>
public class LibraryCard : BaseEntity
{
    private ICardState? _state;
    private CardStatus _status = CardStatus.Active;

    public Guid ReaderId { get; set; }
    public Reader Reader { get; set; } = null!;

    /// <summary>Dạng LC-2026-000123.</summary>
    public string CardNo { get; set; } = null!;
    public DateOnly IssuedAt { get; set; }
    public DateOnly ExpiresAt { get; set; }

    public CardStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            _state = null; // Đồng bộ lại State object nếu Status được gán từ EF Core hoặc unit test.
        }
    }

    public int QrVersion { get; set; } = 1;
    public string? LockReason { get; set; }

    public ICollection<CardEvent> Events { get; set; } = new List<CardEvent>();

    public ICardState State => _state ??= CardStateFactory.FromStatus(_status);

    /// <summary>Factory Method: cấp thẻ mới ở trạng thái Active hợp lệ (BR-40).</summary>
    public static LibraryCard Issue(
        Reader reader,
        string cardNo,
        DateOnly issuedAt,
        int validMonths = 12,
        Guid? byUserId = null,
        string? note = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        if (string.IsNullOrWhiteSpace(cardNo))
            throw new BusinessRuleException("BR-40", "Số thẻ không được để trống.");
        if (validMonths <= 0)
            throw new BusinessRuleException("BR-40", "Thời hạn thẻ phải lớn hơn 0 tháng.");

        var card = new LibraryCard
        {
            Reader = reader,
            ReaderId = reader.Id,
            CardNo = cardNo,
            IssuedAt = issuedAt,
            ExpiresAt = issuedAt.AddMonths(validMonths),
            Status = CardStatus.Active,
            QrVersion = 1,
        };
        card._state = new ActiveState();
        card.Events.Add(new CardEvent
        {
            Card = card,
            Action = CardAction.Issue,
            NewExpiresAt = card.ExpiresAt,
            ByUserId = byUserId,
            Note = string.IsNullOrWhiteSpace(note) ? "Cấp thẻ lần đầu" : note.Trim(),
        });
        return card;
    }

    /// <summary>Thẻ dùng được để mượn: đang Active (theo ICardState) và chưa quá ngày hết hạn (BR-41, BR-43).</summary>
    public bool IsUsable(DateOnly today) => State.CanBorrow() && today <= ExpiresAt;

    /// <summary>Gia hạn thẻ (BR-44). Trả về bản ghi lịch sử CardEvent.</summary>
    public CardEvent Renew(int months, DateOnly today, Guid? byUserId = null, string? note = null)
    {
        if (months <= 0)
            throw new BusinessRuleException("BR-44", "Số tháng gia hạn phải lớn hơn 0.");

        var oldExpiresAt = ExpiresAt;
        State.Renew(this, months, today);
        return RecordEvent(CardAction.Renew, oldExpiresAt, ExpiresAt, byUserId,
            string.IsNullOrWhiteSpace(note) ? $"Gia hạn thêm {months} tháng" : note.Trim());
    }

    /// <summary>Cấp lại thẻ: tăng QrVersion để vô hiệu mọi QR cũ (BR-45).</summary>
    public CardEvent Reissue(Guid? byUserId = null, string? note = null)
    {
        State.Reissue(this);
        return RecordEvent(CardAction.Reissue, ExpiresAt, ExpiresAt, byUserId,
            string.IsNullOrWhiteSpace(note) ? $"Cấp lại thẻ (phiên bản QR {QrVersion})" : note.Trim());
    }

    /// <summary>Khóa tạm thời thẻ (BR-45).</summary>
    public CardEvent Lock(string reason, Guid? byUserId = null)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("BR-45", "Vui lòng nhập lý do khóa thẻ.");
        if (_status == CardStatus.Revoked)
            throw new BusinessRuleException("BR-45", "Thẻ đã hủy vĩnh viễn, không thể khóa.", "Thẻ đã bị hủy");

        var trimmed = reason.Trim();
        State.Lock(this, trimmed);
        return RecordEvent(CardAction.Lock, ExpiresAt, ExpiresAt, byUserId, trimmed);
    }

    /// <summary>Mở khóa thẻ: còn hạn → Active, quá hạn → Expired (spec 7.1).</summary>
    public CardEvent Unlock(DateOnly today, Guid? byUserId = null, string? note = null)
    {
        State.Unlock(this, today);
        return RecordEvent(CardAction.Unlock, ExpiresAt, ExpiresAt, byUserId,
            string.IsNullOrWhiteSpace(note) ? "Mở khóa thẻ" : note.Trim());
    }

    /// <summary>Hủy thẻ vĩnh viễn (BR-45).</summary>
    public CardEvent Revoke(Guid? byUserId = null, string? note = null)
    {
        if (_status == CardStatus.Revoked)
            throw new BusinessRuleException("BR-45", "Thẻ đã ở trạng thái hủy.", "Thẻ đã bị hủy");

        State.Revoke(this);
        return RecordEvent(CardAction.Revoke, ExpiresAt, ExpiresAt, byUserId,
            string.IsNullOrWhiteSpace(note) ? "Hủy thẻ vĩnh viễn" : note.Trim());
    }

    /// <summary>Đánh dấu hết hạn nếu quá ngày hết hạn (BR-46, CardExpiryJob).</summary>
    public CardEvent? ExpireIfPastDue(DateOnly today, string? note = null)
    {
        if (!State.Expire(this, today)) return null;
        return RecordEvent(CardAction.Expire, ExpiresAt, ExpiresAt, null,
            string.IsNullOrWhiteSpace(note) ? "CardExpiryJob: thẻ quá hạn" : note.Trim());
    }

    internal void SetState(ICardState newState)
    {
        _state = newState;
        _status = newState.Name;
    }

    internal void ExtendTo(DateOnly newExpiry)
    {
        if (newExpiry <= IssuedAt)
            throw new BusinessRuleException("BR-44", "Ngày hết hạn mới phải sau ngày cấp thẻ.");
        ExpiresAt = newExpiry;
    }

    internal void BumpQrVersion() => QrVersion++;

    internal void SetLockReason(string? reason) => LockReason = reason;

    private CardEvent RecordEvent(
        CardAction action,
        DateOnly? oldExpiresAt,
        DateOnly? newExpiresAt,
        Guid? byUserId,
        string? note)
    {
        var ev = new CardEvent
        {
            CardId = Id,
            Card = this,
            Action = action,
            OldExpiresAt = oldExpiresAt,
            NewExpiresAt = newExpiresAt,
            ByUserId = byUserId,
            Note = note,
        };
        Events.Add(ev);
        return ev;
    }
}
