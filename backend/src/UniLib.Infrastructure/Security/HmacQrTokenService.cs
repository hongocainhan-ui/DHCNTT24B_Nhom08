using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using UniLib.Application.Common.Interfaces;
using UniLib.Domain.Entities;

namespace UniLib.Infrastructure.Security;

public sealed class QrOptions
{
    public const string SectionName = "Qr";

    /// <summary>Khóa bí mật HMAC-SHA256 cho mã QR thẻ bạn đọc (BR-42). Đặt qua user-secrets.</summary>
    public string SecretKey { get; set; } = string.Empty;
}

/// <summary>
/// Tạo và xác thực chữ ký HMAC-SHA256 cho mã QR thẻ bạn đọc (BR-42, BR-43):
/// <c>ULC1.{CardNo}.{QrVersion}.{yyyyMMdd}.{base64url-hmac}</c>.
/// Không chứa thông tin cá nhân; so chữ ký bằng CryptographicOperations.FixedTimeEquals.
/// </summary>
public sealed class HmacQrTokenService : IQrTokenService
{
    private const string Prefix = "ULC1";
    private const string DateFormat = "yyyyMMdd";
    private readonly byte[] _secretKey;

    public HmacQrTokenService(IOptions<QrOptions> options)
        : this(options.Value.SecretKey)
    {
    }

    public HmacQrTokenService(string secretKey)
    {
        if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Length < 16)
            throw new InvalidOperationException("Thiếu cấu hình Qr:SecretKey (tối thiểu 16 ký tự). Hãy đặt bằng user-secrets.");
        _secretKey = Encoding.UTF8.GetBytes(secretKey);
    }

    public string CreateToken(LibraryCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var expiry = card.ExpiresAt.ToString(DateFormat, CultureInfo.InvariantCulture);
        var payload = $"{Prefix}.{card.CardNo}.{card.QrVersion}.{expiry}";
        var sig = ComputeSignature(payload);
        return $"{payload}.{sig}";
    }

    public QrTokenParseResult ParseAndVerifySignature(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return QrTokenParseResult.Invalid("Mã QR trống hoặc không hợp lệ.");

        var parts = token.Trim().Split('.');
        if (parts.Length != 5 || !string.Equals(parts[0], Prefix, StringComparison.Ordinal))
            return QrTokenParseResult.Invalid("Định dạng mã QR không hợp lệ.");

        var cardNo = parts[1];
        if (string.IsNullOrWhiteSpace(cardNo))
            return QrTokenParseResult.Invalid("Mã QR thiếu số thẻ.");

        if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var qrVersion) || qrVersion <= 0)
            return QrTokenParseResult.Invalid("Phiên bản mã QR không hợp lệ.");

        if (!DateOnly.TryParseExact(parts[3], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiresAt))
            return QrTokenParseResult.Invalid("Ngày hết hạn trong mã QR không hợp lệ.");

        var providedSig = parts[4];
        var payload = $"{parts[0]}.{parts[1]}.{parts[2]}.{parts[3]}";
        var expectedSigBytes = ComputeSignatureBytes(payload);
        byte[] providedSigBytes;
        try
        {
            providedSigBytes = FromBase64Url(providedSig);
        }
        catch (FormatException)
        {
            return QrTokenParseResult.Invalid("Chữ ký mã QR bị hỏng hoặc giả mạo.");
        }

        // So sánh thời gian hằng để chống timing attack (spec mục 10).
        if (!CryptographicOperations.FixedTimeEquals(expectedSigBytes, providedSigBytes))
            return QrTokenParseResult.Invalid("Chữ ký mã QR không hợp lệ (nghi ngờ QR giả mạo).");

        return new QrTokenParseResult(true, cardNo, qrVersion, expiresAt);
    }

    private string ComputeSignature(string payload) => ToBase64Url(ComputeSignatureBytes(payload));

    private byte[] ComputeSignatureBytes(string payload)
    {
        using var hmac = new HMACSHA256(_secretKey);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
    }

    private static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static byte[] FromBase64Url(string value)
    {
        var s = value.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
            case 1: throw new FormatException("Invalid base64url length.");
        }
        return Convert.FromBase64String(s);
    }
}
