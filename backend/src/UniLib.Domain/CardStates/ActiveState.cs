using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

namespace UniLib.Domain.CardStates;

/// <summary>Thẻ đang hoạt động: được mượn nếu chưa quá ngày hết hạn (BR-41).</summary>
public sealed class ActiveState : ICardState
{
    public CardStatus Name => CardStatus.Active;

    public bool CanBorrow() => true;

    public void Renew(LibraryCard card, int months, DateOnly today)
    {
        // BR-44: ngày hết hạn mới = max(hôm nay, ngày hết hạn cũ) + số tháng.
        var baseDate = card.ExpiresAt > today ? card.ExpiresAt : today;
        card.ExtendTo(baseDate.AddMonths(months));
    }

    public void Reissue(LibraryCard card)
    {
        // BR-45: tăng QrVersion để vô hiệu mọi mã QR cũ.
        card.BumpQrVersion();
    }

    public void Lock(LibraryCard card, string reason)
    {
        card.SetLockReason(reason);
        card.SetState(new LockedState());
    }

    public void Unlock(LibraryCard card, DateOnly today) =>
        throw new BusinessRuleException("BR-45", "Thẻ đang hoạt động, không cần mở khóa.", "Thao tác không hợp lệ");

    public void Revoke(LibraryCard card)
    {
        card.SetLockReason(null);
        card.SetState(new RevokedState());
    }

    public bool Expire(LibraryCard card, DateOnly today)
    {
        if (card.ExpiresAt >= today) return false;
        card.SetState(new ExpiredState());
        return true;
    }
}
