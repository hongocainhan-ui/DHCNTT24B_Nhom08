using UniLib.Domain.Entities;
using UniLib.Domain.Enums;

namespace UniLib.Domain.CardStates;

/// <summary>
/// State pattern cho thẻ bạn đọc (BR-41, BR-44, BR-45, spec mục 5 &amp; 9).
/// Mỗi trạng thái tự quyết định có được mượn, gia hạn, cấp lại, khóa, mở khóa, hủy hay không.
/// </summary>
public interface ICardState
{
    CardStatus Name { get; }
    bool CanBorrow();
    void Renew(LibraryCard card, int months, DateOnly today);
    void Reissue(LibraryCard card);
    void Lock(LibraryCard card, string reason);
    void Unlock(LibraryCard card, DateOnly today);
    void Revoke(LibraryCard card);
    bool Expire(LibraryCard card, DateOnly today);
}

/// <summary>Tạo đối tượng trạng thái tương ứng từ giá trị enum lưu trong CSDL.</summary>
public static class CardStateFactory
{
    public static ICardState FromStatus(CardStatus status) => status switch
    {
        CardStatus.Active => new ActiveState(),
        CardStatus.Expired => new ExpiredState(),
        CardStatus.Locked => new LockedState(),
        CardStatus.Revoked => new RevokedState(),
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Trạng thái thẻ không hợp lệ."),
    };
}
