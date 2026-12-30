using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

namespace UniLib.Domain.CardStates;

/// <summary>Thẻ tạm khóa: không được mượn; mở khóa sẽ về Active hoặc Expired tùy hạn thẻ (spec 7.1).</summary>
public sealed class LockedState : ICardState
{
    public CardStatus Name => CardStatus.Locked;

    public bool CanBorrow() => false;

    public void Renew(LibraryCard card, int months, DateOnly today) =>
        throw new BusinessRuleException("BR-44", "Thẻ đang bị khóa, vui lòng mở khóa trước khi gia hạn.", "Không thể gia hạn thẻ");

    public void Reissue(LibraryCard card)
    {
        // Cho phép cấp lại khi khóa vì mất thẻ / lộ QR (BR-45).
        card.BumpQrVersion();
    }

    public void Lock(LibraryCard card, string reason)
    {
        card.SetLockReason(reason);
    }

    public void Unlock(LibraryCard card, DateOnly today)
    {
        card.SetLockReason(null);
        // Sơ đồ trạng thái 7.1: mở khóa còn hạn -> Active, quá hạn -> Expired.
        card.SetState(card.ExpiresAt < today ? new ExpiredState() : new ActiveState());
    }

    public void Revoke(LibraryCard card)
    {
        card.SetLockReason(null);
        card.SetState(new RevokedState());
    }

    public bool Expire(LibraryCard card, DateOnly today) => false;
}
