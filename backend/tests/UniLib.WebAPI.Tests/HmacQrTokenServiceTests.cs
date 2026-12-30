using UniLib.Domain.Entities;
using UniLib.Infrastructure.Security;

namespace UniLib.WebAPI.Tests;

public sealed class HmacQrTokenServiceTests
{
    private const string Secret = "super-secret-qr-key-for-unit-tests-123456";
    private static readonly DateOnly Today = new(2026, 12, 30);

    private static LibraryCard CreateCard(string cardNo = "LC-2026-000123")
    {
        var reader = new Reader
        {
            ReaderCode = "SV001",
            FullName = "Nguyễn Văn An",
            Email = "sv001@unilib.local",
            PasswordHash = "hash",
        };
        return LibraryCard.Issue(reader, cardNo, Today, validMonths: 12);
    }

    [Fact]
    public void CreateAndVerify_ValidToken_SucceedsWithoutPersonalInfo()
    {
        var service = new HmacQrTokenService(Secret);
        var card = CreateCard();

        var token = service.CreateToken(card);
        var parsed = service.ParseAndVerifySignature(token);

        Assert.StartsWith("ULC1.LC-2026-000123.1.20271230.", token);
        Assert.DoesNotContain("Nguyễn Văn An", token);
        Assert.DoesNotContain("sv001@unilib.local", token);
        Assert.True(parsed.IsValid);
        Assert.Equal(card.CardNo, parsed.CardNo);
        Assert.Equal(card.QrVersion, parsed.QrVersion);
        Assert.Equal(card.ExpiresAt, parsed.ExpiresAt);
    }

    [Fact]
    public void Verify_TamperedSignature_Fails()
    {
        var service = new HmacQrTokenService(Secret);
        var token = service.CreateToken(CreateCard());
        var tampered = token[..^2] + (token[^2] == 'A' ? "BB" : "AA");

        var parsed = service.ParseAndVerifySignature(tampered);

        Assert.False(parsed.IsValid);
    }

    [Fact]
    public void Verify_TamperedVersion_Fails()
    {
        var service = new HmacQrTokenService(Secret);
        var token = service.CreateToken(CreateCard());
        var tampered = token.Replace(".1.", ".2.");

        var parsed = service.ParseAndVerifySignature(tampered);

        Assert.False(parsed.IsValid);
    }

    [Fact]
    public void Verify_SignedWithDifferentSecret_Fails()
    {
        var issuer = new HmacQrTokenService(Secret);
        var verifier = new HmacQrTokenService("another-completely-different-secret-key-999");

        var token = issuer.CreateToken(CreateCard());
        var parsed = verifier.ParseAndVerifySignature(token);

        Assert.False(parsed.IsValid);
    }

    [Fact]
    public void Reissue_ProducesTokenWithNewVersion()
    {
        var service = new HmacQrTokenService(Secret);
        var card = CreateCard();
        var oldToken = service.CreateToken(card);

        card.Reissue();
        var newToken = service.CreateToken(card);

        Assert.NotEqual(oldToken, newToken);
        Assert.Equal(1, service.ParseAndVerifySignature(oldToken).QrVersion);
        Assert.Equal(2, service.ParseAndVerifySignature(newToken).QrVersion);
    }
}
