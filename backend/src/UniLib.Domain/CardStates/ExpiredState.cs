using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

namespace UniLib.Domain.CardStates;

/// <summary>Thẻ đã hết hạn: không được mượn; gia hạn sẽ chuyển lại về Active (BR-44).</summary>
public sealed class ExpiredState : ICardState
{
    public CardStatus Name => CardStatus.Expired;

    public bool CanBorrow() => false;

    public void Renew(LibraryCard card, int months, DateOnly today)
    {
        // BR-44: thẻ hết hạn gia hạn tính từ hôm nay và trở lại Hoạt động.
        card.ExtendTo(today.AddMonths(months));
        card.SetState(new ActiveState());
    }

    public void Reissue(LibraryCard card) =>
        throw new BusinessRuleException("BR-45", "Thẻ đã hết hạn, vui lòng gia hạn thẻ trước khi cấp lại.", "Không thể cấp lại thẻ");

    public void Lock(LibraryCard card, string reason)
    {
        card.SetLockReason(reason);
        card.SetState(new LockedState());
    }

    public void Unlock(LibraryCard card, DateOnly today) =>
        throw new BusinessRuleException("BR-45", "Thẻ đang hết hạn, vui lòng gia hạn thay vì mở khóa.", "Thao tác không hợp lệ");

    public void Revoke(LibraryCard card)
    {
        card.SetLockReason(null);
        card.SetState(new RevokedState());
    }

    public bool Expire(LibraryCard card, DateOnly today) => false;
}
