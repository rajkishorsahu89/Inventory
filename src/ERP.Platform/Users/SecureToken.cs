using System.Security.Cryptography;
using System.Text;

namespace ERP.Platform.Users;

// One-time link tokens (password reset) — unlike PasswordHasher's PBKDF2 (needed to
// slow down brute-forcing a low-entropy human password) or backup codes (short,
// human-typed), a reset token is 256 bits of randomness the recipient never types,
// only clicks. A single fast SHA-256 hash for storage/lookup is the normal choice
// here: nobody is going to brute-force 2^256 possibilities, and a slow KDF would
// just add pointless latency.
public static class SecureToken
{
    public static string Generate()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    public static string Hash(string token)
        => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
