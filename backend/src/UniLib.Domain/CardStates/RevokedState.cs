using UniLib.Domain.Entities;
using UniLib.Domain.Enums;
using UniLib.Domain.Exceptions;

namespace UniLib.Domain.CardStates;

/// <summary>Thẻ đã hủy vĩnh viễn: trạng thái kết thúc, cần cấp thẻ mới (BR-45).</summary>
public sealed class RevokedState : ICardState
{
    public CardStatus Name => CardStatus.Revoked;

    public bool CanBorrow() => false;

    public void Renew(LibraryCard card, int months, DateOnly today) =>
        throw new BusinessRuleException("BR-45", "Thẻ đã hủy vĩnh viễn, cần cấp thẻ mới.", "Thẻ đã bị hủy");

    public void Reissue(LibraryCard card) =>
        throw new BusinessRuleException("BR-45", "Thẻ đã hủy vĩnh viễn, cần cấp thẻ mới.", "Thẻ đã bị hủy");

    public void Lock(LibraryCard card, string reason) { }

    public void Unlock(LibraryCard card, DateOnly today) =>
        throw new BusinessRuleException("BR-45", "Thẻ đã hủy vĩnh viễn, cần cấp thẻ mới.", "Thẻ đã bị hủy");

    public void Revoke(LibraryCard card) { }

    public bool Expire(LibraryCard card, DateOnly today) => false;
}
