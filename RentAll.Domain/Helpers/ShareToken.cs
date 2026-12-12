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

    /// <summary>
    /// Cleans a token copied from a link: trims it, removes invisible characters (soft hyphen, zero-width spaces, BOM)
    /// and turns look-alike dashes into a plain '-'.
    /// </summary>
    public static string Normalize(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return string.Empty;

        var t = token.Trim()
            .Replace("\u00AD", string.Empty, StringComparison.Ordinal)
            .Replace("\u200B", string.Empty, StringComparison.Ordinal)
            .Replace("\u200C", string.Empty, StringComparison.Ordinal)
            .Replace("\u200D", string.Empty, StringComparison.Ordinal)
            .Replace("\uFEFF", string.Empty, StringComparison.Ordinal);

        Span<char> buffer = stackalloc char[t.Length];
        var written = 0;
        foreach (var ch in t)
        {
            buffer[written++] = ch switch
            {
                '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2015' or '\u2212' or '\uFE58' or '\uFE63' or '\uFF0D' => '-',
                _ => ch
            };
        }

        return new string(buffer[..written]);
    }
}
