namespace UniLib.Domain.Common;

/// <summary>Bảng nào cũng có created_at, updated_at (spec mục 11). AppDbContext tự điền khi lưu.</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}
