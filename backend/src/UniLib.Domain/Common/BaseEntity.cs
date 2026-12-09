namespace UniLib.Domain.Common;

/// <summary>Lớp gốc của mọi entity: khóa chính uuid (UUID v7, sinh ở phía code) + thời điểm tạo/sửa (UTC).</summary>
public abstract class BaseEntity : IAuditable
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
