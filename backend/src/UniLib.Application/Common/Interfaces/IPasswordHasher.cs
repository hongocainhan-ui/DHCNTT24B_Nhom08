namespace UniLib.Application.Common.Interfaces;

/// <summary>Băm và kiểm tra mật khẩu (Infrastructure cài đặt bằng BCrypt).</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
