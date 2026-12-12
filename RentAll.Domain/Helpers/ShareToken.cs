using System.Security.Cryptography;
using System.Text;

namespace RentAll.Domain.Helpers;

/// <summary>
/// Share link tokens: a random URL-safe token goes to the user, only its SHA-256 hash is stored.
/// </summary>
public static class ShareToken
{
    public static string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        return token;
    }

    public static string ComputeSha256Hex(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
