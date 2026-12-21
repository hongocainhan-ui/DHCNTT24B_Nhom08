using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>
/// Thẻ bạn đọc QR có thời hạn (đề bài R6, BR-40 → BR-46).
/// Mã QR không lưu trong CSDL: nó được tạo lại từ CardNo + QrVersion + ExpiresAt và ký HMAC-SHA256 (BR-42).
/// Tăng QrVersion là mọi QR cũ mất hiệu lực (BR-45).
/// </summary>
public class LibraryCard : BaseEntity
{
    public Guid ReaderId { get; set; }
    public Reader Reader { get; set; } = null!;

    /// <summary>Dạng LC-2026-000123.</summary>
    public string CardNo { get; set; } = null!;
    public DateOnly IssuedAt { get; set; }
    public DateOnly ExpiresAt { get; set; }
    public CardStatus Status { get; set; } = CardStatus.Active;
    public int QrVersion { get; set; } = 1;
    public string? LockReason { get; set; }

    public ICollection<CardEvent> Events { get; set; } = new List<CardEvent>();

    /// <summary>
    /// Thẻ dùng được để mượn: đang Active và chưa quá hạn (BR-41, BR-43).
    /// Bản tạm cho phần mượn sách; khi có State pattern (ICardState) thì đổi thành
    /// <c>State.CanBorrow() &amp;&amp; today &lt;= ExpiresAt</c>.
    /// </summary>
    public bool IsUsable(DateOnly today) => Status == CardStatus.Active && today <= ExpiresAt;
}
