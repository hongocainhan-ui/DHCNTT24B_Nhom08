using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>Phiếu nhập / phiếu thanh lý. Chỉ qua phiếu mới được thêm hoặc loại bản sao (BR-12).</summary>
public class StockReceipt : BaseEntity
{
    public string Code { get; set; } = null!;
    public StockReceiptType Type { get; set; }
    public Guid CreatedById { get; set; }
    public string? Note { get; set; }

    public ICollection<StockReceiptItem> Items { get; set; } = new List<StockReceiptItem>();
}

public class StockReceiptItem : BaseEntity
{
    public Guid ReceiptId { get; set; }
    public StockReceipt Receipt { get; set; } = null!;

    public Guid BookCopyId { get; set; }
    public BookCopy BookCopy { get; set; } = null!;

    /// <summary>Lý do thanh lý (hư nặng, mất…); để trống với phiếu nhập.</summary>
    public string? Reason { get; set; }
}
