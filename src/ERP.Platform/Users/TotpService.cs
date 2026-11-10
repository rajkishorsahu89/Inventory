using System.Security.Cryptography;
using System.Text;

namespace ERP.Platform.Users;

// RFC 6238 TOTP (the standard 6-digit authenticator-app code — Google
// Authenticator, Authy, etc.) via System.Security.Cryptography.HMACSHA1 directly,
// same "framework primitives, no extra package" approach as PasswordHasher. The
// secret is base32-encoded (the near-universal convention for otpauth:// URIs /
// manual entry into an authenticator app), which .NET has no built-in codec for,
// hence the small RFC 4648 encoder/decoder below.
public static class TotpService
{
    private const int SecretBytes = 20; // 160 bits, RFC 4226's recommended HMAC-SHA1 key size
    private const int Digits = 6;
    private const int StepSeconds = 30;
    private const int DriftSteps = 1; // tolerate one 30s step of clock drift either side

    public static string GenerateSecret()
        => Base32Encode(RandomNumberGenerator.GetBytes(SecretBytes));

    // Recovery codes shown once alongside enrollment (see MfaBackupCode) — a
    // separate alphabet from Base32Alphabet's TOTP-secret use, deliberately
    // excluding visually-ambiguous characters (0/O, 1/I/L) since a human has to
    // read and type these back accurately, unlike a secret scanned by an app.
    private const string BackupCodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int BackupCodeLength = 10;

    public static string GenerateBackupCode()
    {
        var bytes = RandomNumberGenerator.GetBytes(BackupCodeLength);
        var chars = new char[BackupCodeLength];
        for (var i = 0; i < BackupCodeLength; i++)
            chars[i] = BackupCodeAlphabet[bytes[i] % BackupCodeAlphabet.Length];

        return $"{new string(chars, 0, 5)}-{new string(chars, 5, 5)}";
    }

    // A user may type a backup code back without the hyphen or in lowercase —
    // normalize before hashing (at issue time) and before comparing (at verify
    // time) so both sides agree regardless of how it was entered.
    public static string NormalizeBackupCode(string code)
        => code.Replace("-", "").Trim().ToUpperInvariant();

    public static string GenerateOtpAuthUri(string email, string secret, string issuer = "StackKit Labs | ERP Platform")
        => $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(email)}" +
           $"?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&digits={Digits}&period={StepSeconds}";

    public static bool ValidateCode(string secret, string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != Digits || !code.All(char.IsDigit))
            return false;

        var key = Base32Decode(secret);
        var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / StepSeconds;

        for (var drift = -DriftSteps; drift <= DriftSteps; drift++)
        {
            if (ComputeCode(key, currentStep + drift) == code)
                return true;
        }

        return false;
    }

    private static string ComputeCode(byte[] key, long counter)
    {
        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        var hash = HMACSHA1.HashData(key, counterBytes);

        var offset = hash[^1] & 0x0F;
        var binaryCode =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        var truncated = binaryCode % (int)Math.Pow(10, Digits);
        return truncated.ToString().PadLeft(Digits, '0');
    }

    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static string Base32Encode(byte[] data)
    {
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;

        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                result.Append(Base32Alphabet[(buffer >> bitsLeft) & 0x1F]);
            }
        }

        if (bitsLeft > 0)
            result.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 0x1F]);

        return result.ToString();
    }

    private static byte[] Base32Decode(string base32)
    {
        var cleaned = base32.Trim().TrimEnd('=').ToUpperInvariant();
        var bytes = new List<byte>((cleaned.Length * 5) / 8);
        int buffer = 0, bitsLeft = 0;

        foreach (var c in cleaned)
        {
            var value = Base32Alphabet.IndexOf(c);
            if (value < 0)
                continue;

            buffer = (buffer << 5) | value;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                bytes.Add((byte)((buffer >> bitsLeft) & 0xFF));
            }
        }

        return bytes.ToArray();
    }
}
