using System.Security.Cryptography;
using System.Text;
using HappyChat.Application.Common.Interfaces;

namespace HappyChat.Application.Common.Services;

public class VerificationCodeService : IVerificationCodeService
{
    public string Generate() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public string Hash(string key, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{key}:{code}")));

    public bool Matches(string key, string code, string expectedHash)
    {
        var actual = Encoding.UTF8.GetBytes(Hash(key, code));
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        // Tempo constante: não revela pelo tempo de resposta quantos caracteres bateram.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
