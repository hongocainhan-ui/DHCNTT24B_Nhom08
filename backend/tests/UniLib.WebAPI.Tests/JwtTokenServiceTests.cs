using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using UniLib.Domain.Entities;
using UniLib.Infrastructure.Security;

namespace UniLib.WebAPI.Tests;

public sealed class JwtTokenServiceTests
{
    private static JwtTokenService CreateService() => new(Options.Create(new JwtOptions
    {
        Issuer = "UniLib",
        Audience = "UniLib.Client",
        SecretKey = "test-jwt-secret-key-at-least-32-bytes-long",
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7,
    }));

    [Fact]
    public void CreateAccessToken_ContainsExpectedClaims()
    {
        var service = CreateService();
        var reader = new Reader
        {
            ReaderCode = "SV001",
            FullName = "Nguyễn Văn An",
            Email = "sv001@unilib.local",
            PasswordHash = "hash",
        };

        var jwt = service.CreateAccessToken(reader, "Reader");
        var handler = new JwtSecurityTokenHandler();
        var parsed = handler.ReadJwtToken(jwt);

        Assert.Equal("UniLib", parsed.Issuer);
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == reader.Id.ToString());
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Reader");
        Assert.Contains(parsed.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == reader.Email);
    }

    [Fact]
    public void RefreshToken_AndHash_AreUniqueAndDeterministic()
    {
        var service = CreateService();
        var t1 = service.GenerateRefreshToken();
        var t2 = service.GenerateRefreshToken();

        Assert.NotEqual(t1, t2);
        Assert.Equal(service.HashToken(t1), service.HashToken(t1));
        Assert.NotEqual(service.HashToken(t1), service.HashToken(t2));
    }
}
