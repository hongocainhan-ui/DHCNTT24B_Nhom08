using System.Security.Claims;
using UniLib.Application.Common.Interfaces;

namespace UniLib.WebAPI.Infrastructure;

/// <summary>Đọc người dùng hiện tại từ JWT (claim "sub" / NameIdentifier và Role). Phần cấp JWT do Kim Ngân làm.</summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal?.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);
}
