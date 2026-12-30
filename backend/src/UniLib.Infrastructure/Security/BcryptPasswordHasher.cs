using UniLib.Application.Common.Interfaces;

namespace UniLib.Infrastructure.Security;

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: WorkFactor);

    public bool Verify(string password, string hash) =>
        !string.IsNullOrEmpty(password) &&
        !string.IsNullOrEmpty(hash) &&
        BCrypt.Net.BCrypt.Verify(password, hash);
}
