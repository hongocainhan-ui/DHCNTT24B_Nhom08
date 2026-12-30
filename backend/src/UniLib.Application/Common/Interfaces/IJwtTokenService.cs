using UniLib.Domain.Entities;

namespace UniLib.Application.Common.Interfaces;

/// <summary>Dịch vụ sinh JWT access token (15 phút) và refresh token (7 ngày).</summary>
public interface IJwtTokenService
{
    int AccessTokenMinutes { get; }
    int RefreshTokenDays { get; }

    string CreateAccessToken(User user, string role);
    string GenerateRefreshToken();
    string HashToken(string token);
}
