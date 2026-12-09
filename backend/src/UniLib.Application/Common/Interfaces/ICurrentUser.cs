namespace UniLib.Application.Common.Interfaces;

/// <summary>Người đang gọi API, đọc từ JWT. Null khi chưa đăng nhập.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    /// <summary>"Reader", "Librarian" hoặc "Admin".</summary>
    string? Role { get; }
    bool IsAuthenticated => UserId is not null;
}
