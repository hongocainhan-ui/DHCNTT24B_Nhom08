using Microsoft.Extensions.Options;
using UniLib.Domain.Entities;
using UniLib.Infrastructure.Security;

namespace UniLib.WebAPI.Tests;

/// <summary>Token QR có chữ ký HMAC (BR-42) — phần dùng cho mượn tại quầy.</summary>
public class QrTokenTests
{
    private static HmacQrTokenService Service(string key = "test-key-0123456789-0123456789-abcdef") =>
        new(Options.Create(new QrOptions { SecretKey = key }));

    private static readonly LibraryCard Card = new()
    {
        CardNo = "LC-2026-000123", QrVersion = 2, ExpiresAt = new DateOnly(2027, 12, 7),
    };

    [Fact]
    public void TaoRoiDoc_DungNoiDung()
    {
        var token = Service().CreateToken(Card);

        Assert.StartsWith("ULC1.LC-2026-000123.2.20271207.", token);
        Assert.Equal(new("LC-2026-000123", 2, new DateOnly(2027, 12, 7)), Service().Read(token));
    }

    [Fact]
    public void SuaNoiDung_SaiChuKy_TraVeNull()
    {
        var forged = Service().CreateToken(Card).Replace(".2.", ".3.");

        Assert.Null(Service().Read(forged));
    }

    [Fact]
    public void KhoaKhac_KhongDocDuoc()
    {
        var token = Service().CreateToken(Card);

        Assert.Null(Service("another-key-0123456789-0123456789-xyz").Read(token));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("ULC1.LC-1.x.20271207.sig")]
    public void SaiDinhDang_TraVeNull(string token) => Assert.Null(Service().Read(token));

    [Fact]
    public void ThieuKhoa_BaoLoiRoRang() =>
        Assert.Throws<InvalidOperationException>(() => Service(""));
}
