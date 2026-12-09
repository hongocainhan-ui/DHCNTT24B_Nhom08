using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>Lịch sử thao tác trên thẻ: cấp, gia hạn, cấp lại, khóa… (dùng để demo và đối soát).</summary>
public class CardEvent : BaseEntity
{
    public Guid CardId { get; set; }
    public LibraryCard Card { get; set; } = null!;

    public CardAction Action { get; set; }
    public DateOnly? OldExpiresAt { get; set; }
    public DateOnly? NewExpiresAt { get; set; }
    /// <summary>Nhân viên thực hiện; null nếu do job hệ thống (vd. CardExpiryJob).</summary>
    public Guid? ByUserId { get; set; }
    public string? Note { get; set; }
}
