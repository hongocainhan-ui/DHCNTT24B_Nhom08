using UniLib.Domain.Common;

namespace UniLib.Domain.Entities;

/// <summary>Refresh token (7 ngày). Chỉ lưu hash, không lưu token gốc.</summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}

/// <summary>Yêu cầu đặt lại mật khẩu qua email, hết hạn sau 30 phút (BR-03).</summary>
public class PasswordReset : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
