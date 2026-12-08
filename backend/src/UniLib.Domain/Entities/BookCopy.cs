using UniLib.Domain.Common;
using UniLib.Domain.Enums;

namespace UniLib.Domain.Entities;

/// <summary>Một bản sao vật lý của đầu sách, có mã vạch riêng (BR-10).</summary>
public class BookCopy : BaseEntity
{
    public Guid BookId { get; set; }
    public Book Book { get; set; } = null!;

    /// <summary>Mã vạch dạng TL-000045-03 (mã sách + số thứ tự bản sao).</summary>
    public string Barcode { get; set; } = null!;
    public Guid? ShelfId { get; set; }
    public Shelf? Shelf { get; set; }

    public CopyCondition Condition { get; set; } = CopyCondition.New;
    public CopyStatus Status { get; set; } = CopyStatus.Available;

    public ICollection<LoanItem> LoanItems { get; set; } = new List<LoanItem>();
}
