using UniLib.Domain.Entities;

namespace UniLib.Application.Common.Interfaces;

/// <summary>
/// Tạo và đọc token trong mã QR của thẻ (BR-42): <c>ULC1.{số thẻ}.{phiên bản}.{hạn dùng yyyyMMdd}.{chữ ký}</c>.
/// Chỉ kiểm tra định dạng + chữ ký HMAC-SHA256; phần đối chiếu với thẻ trong CSDL (tồn tại, đúng phiên bản,
/// còn hạn, đang hoạt động — BR-43) nằm ở <c>QrCardResolver</c> và <c>VerifyCardQrCommandHandler</c>.
/// Cài đặt: Infrastructure/Security/HmacQrTokenService (Kim Ngân phụ trách, phần mượn sách dùng chung).
/// </summary>
public interface IQrTokenService
{
    string CreateToken(LibraryCard card);

    /// <summary>Đọc token; trả về null nếu sai định dạng hoặc sai chữ ký (QR giả).</summary>
    QrTokenPayload? Read(string token);
}

/// <summary>Nội dung đã xác minh chữ ký của một token QR.</summary>
public sealed record QrTokenPayload(string CardNo, int Version, DateOnly ExpiresAt);
