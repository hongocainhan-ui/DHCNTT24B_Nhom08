using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using UniLib.Application.Common.Interfaces;
using UniLib.Domain.Entities;

namespace UniLib.Infrastructure.Security;

/// <summary>Cấu hình mục "Qr" (appsettings / user-secrets). Khóa bí mật KHÔNG commit lên GitHub.</summary>
public sealed class QrOptions
{
    public const string SectionName = "Qr";
    /// <summary>Khóa bí mật HMAC, tối thiểu 32 ký tự. Đặt bằng: dotnet user-secrets set "Qr:SecretKey" "..."</summary>
    public string SecretKey { get; set; } = "";
}

/// <summary>
/// Token QR có chữ ký (BR-42): <c>ULC1.LC-2026-000123.2.20271207.{HMAC-SHA256 dạng base64url}</c>.
/// Không chứa thông tin cá nhân; không có khóa bí mật thì không tự tạo được token hợp lệ.
/// Bản đủ dùng cho mượn sách tại quầy; Kim Ngân bổ sung unit test và dùng cho phần thẻ (R6).
/// </summary>
public sealed class HmacQrTokenService : IQrTokenService
{
    private const string Prefix = "ULC1";
    private readonly byte[] _key;

    public HmacQrTokenService(IOptions<QrOptions> options)
    {
        var secret = options.Value.SecretKey;
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            throw new InvalidOperationException(
                "Thiếu khóa bí mật QR (Qr:SecretKey, tối thiểu 32 ký tự). Đặt bằng: dotnet user-secrets set \"Qr:SecretKey\" \"<chuỗi ngẫu nhiên>\"");
        _key = Encoding.UTF8.GetBytes(secret);
    }

    public string CreateToken(LibraryCard card)
    {
        var body = $"{Prefix}.{card.CardNo}.{card.QrVersion}.{card.ExpiresAt:yyyyMMdd}";
        return $"{body}.{Sign(body)}";
    }

    public QrTokenPayload? Read(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var parts = token.Trim().Split('.');
        if (parts.Length != 5 || parts[0] != Prefix) return null;
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var version)) return null;
        if (!DateOnly.TryParseExact(parts[3], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiresAt))
            return null;

        var body = string.Join('.', parts[..4]);
        var expected = Encoding.ASCII.GetBytes(Sign(body));
        var actual = Encoding.ASCII.GetBytes(parts[4]);
        // So sánh thời gian cố định để không lộ chữ ký qua thời gian phản hồi (spec mục 10).
        if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return null;

        return new QrTokenPayload(parts[1], version, expiresAt);
    }

    private string Sign(string body)
    {
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(body));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
