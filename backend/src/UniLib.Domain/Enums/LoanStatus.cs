namespace UniLib.Domain.Enums;

/// <summary>Trạng thái phiếu mượn.</summary>
public enum LoanStatus
{
    Reserved,
    Borrowing,
    Returned,
    Cancelled,
    PickupExpired
}
