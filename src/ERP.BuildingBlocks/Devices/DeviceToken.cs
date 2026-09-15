using System.Security.Cryptography;
using System.Text;

namespace ERP.BuildingBlocks.Devices;

// A physical device (biometric attendance scanner, etc.) authenticates with a
// static opaque bearer token, not a JWT — unattended hardware can't do refresh
// flows, and immediate revocation (a lost/decommissioned device must stop working
// now, not "eventually") needs a live DB check on every request regardless, which
// a JWT would buy nothing over. Only the SHA-256 hash is ever persisted; the raw
// token is shown to an admin once, at generation time, and never again.
public static class DeviceToken
{
    public static (string RawToken, string Hash) Generate()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        return (raw, Hash(raw));
    }

    public static string Hash(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes);
    }
}
