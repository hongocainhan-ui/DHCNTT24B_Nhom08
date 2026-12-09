namespace UniLib.Domain.Enums;

/// <summary>Trạng thái thẻ bạn đọc (BR-41). Chỉ Active và còn hạn mới được mượn.</summary>
public enum CardStatus
{
    Active,
    Expired,
    Locked,
    Revoked
}
