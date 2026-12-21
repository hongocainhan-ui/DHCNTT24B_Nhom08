using System.Security.Claims;
using UniLib.Application.Common.Interfaces;
using UniLib.Domain.Entities;

namespace UniLib.WebAPI.Infrastructure;

/// <summary>
/// Đọc người dùng hiện tại từ JWT (claim "sub" / NameIdentifier và Role). Phần cấp JWT do Kim Ngân làm.
///
/// Tạm thời cho Development (khi chưa có đăng nhập): gửi header <c>X-Dev-User</c> = mã bạn đọc / mã nhân viên /
/// email / id, vd. <c>SV001</c> hoặc <c>TT001</c>, để thử các API /me/* và API thủ thư trên Swagger.
/// Header này bị bỏ qua hoàn toàn ở môi trường khác và khi request đã có JWT.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor accessor, IWebHostEnvironment environment, IApplicationDbContext db)
    : ICurrentUser
{
    public const string DevHeader = "X-Dev-User";

    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;
    private (Guid Id, string Role)? _devUser;
    private bool _devResolved;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal?.FindFirstValue("sub");
            if (Guid.TryParse(raw, out var id)) return id;
            return DevUser?.Id;
        }
    }

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role) ?? DevUser?.Role;

    private (Guid Id, string Role)? DevUser
    {
        get
        {
            if (_devResolved) return _devUser;
            _devResolved = true;

            if (!environment.IsDevelopment()) return null;
            var key = accessor.HttpContext?.Request.Headers[DevHeader].ToString().Trim();
            if (string.IsNullOrEmpty(key)) return null;

            var lower = key.ToLowerInvariant();
            var isGuid = Guid.TryParse(key, out var guid);
            var user = db.Users.FirstOrDefault(u =>
                (isGuid && u.Id == guid)
                || u.Email.ToLower() == lower
                || (u is Reader && ((Reader)u).ReaderCode.ToLower() == lower)
                || (u is Staff && ((Staff)u).StaffCode.ToLower() == lower));

            _devUser = user switch
            {
                Reader r => (r.Id, "Reader"),
                Librarian l => (l.Id, "Librarian"),
                Admin a => (a.Id, "Admin"),
                _ => null,
            };
            return _devUser;
        }
    }
}
