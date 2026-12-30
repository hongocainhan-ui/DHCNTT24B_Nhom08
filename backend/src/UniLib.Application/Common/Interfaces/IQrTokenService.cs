using UniLib.Domain.Entities;

namespace UniLib.Application.Common.Interfaces;

/// <summary>Kết quả phân tích và kiểm tra chữ ký HMAC của mã QR thẻ bạn đọc (BR-42, BR-43).</summary>
public sealed record QrTokenParseResult(
    bool IsValid,
    string? CardNo = null,
    int QrVersion = 0,
    DateOnly? ExpiresAt = null,
    string? FailureReason = null)
{
    public static QrTokenParseResult Invalid(string reason) => new(false, FailureReason: reason);
}

/// <summary>
/// Tạo và kiểm tra chữ ký số cho token QR: ULC1.{cardNo}.{qrVersion}.{yyyyMMdd}.{signature} (BR-42).
/// Không chứa thông tin cá nhân của bạn đọc.
/// </summary>
public interface IQrTokenService
{
    string CreateToken(LibraryCard card);
    QrTokenParseResult ParseAndVerifySignature(string token);
}
