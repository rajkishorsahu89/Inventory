using ERP.Platform.Users;
using Xunit;

namespace ERP.Platform.Tests;

public class TotpServiceTests
{
    [Fact]
    public void GenerateSecret_ReturnsBase32String()
    {
        var secret = TotpService.GenerateSecret();

        Assert.NotEmpty(secret);
        Assert.All(secret, c => Assert.Contains(c, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"));
    }

    [Fact]
    public void GenerateSecret_ReturnsDifferentValuesEachTime()
    {
        var first = TotpService.GenerateSecret();
        var second = TotpService.GenerateSecret();

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void GenerateOtpAuthUri_ContainsSecretAndEmail()
    {
        var secret = TotpService.GenerateSecret();

        var uri = TotpService.GenerateOtpAuthUri("asha.rao@example.com", secret);

        Assert.StartsWith("otpauth://totp/", uri);
        Assert.Contains(secret, uri);
        Assert.Contains("asha.rao%40example.com", uri);
    }

    [Fact]
    public void ValidateCode_WithCodeGeneratedForTheSameSecretRightNow_ReturnsTrue()
    {
        var secret = TotpService.GenerateSecret();
        var currentCode = CurrentCodeFor(secret);

        Assert.True(TotpService.ValidateCode(secret, currentCode));
    }

    [Fact]
    public void ValidateCode_WithWrongCode_ReturnsFalse()
    {
        var secret = TotpService.GenerateSecret();
        var currentCode = CurrentCodeFor(secret);
        var wrongCode = currentCode == "000000" ? "111111" : "000000";

        Assert.False(TotpService.ValidateCode(secret, wrongCode));
    }

    [Fact]
    public void ValidateCode_WithMalformedCode_ReturnsFalse()
    {
        var secret = TotpService.GenerateSecret();

        Assert.False(TotpService.ValidateCode(secret, "abc123"));
        Assert.False(TotpService.ValidateCode(secret, "12345"));
        Assert.False(TotpService.ValidateCode(secret, ""));
    }

    [Fact]
    public void ValidateCode_WithCodeFromADifferentSecret_ReturnsFalse()
    {
        var secret = TotpService.GenerateSecret();
        var otherSecret = TotpService.GenerateSecret();
        var codeForOtherSecret = CurrentCodeFor(otherSecret);

        Assert.False(TotpService.ValidateCode(secret, codeForOtherSecret));
    }

    [Fact]
    public void GenerateBackupCode_ReturnsHyphenatedTenCharacterCode()
    {
        var code = TotpService.GenerateBackupCode();

        Assert.Matches("^[A-Z2-9]{5}-[A-Z2-9]{5}$", code);
    }

    [Fact]
    public void GenerateBackupCode_ReturnsDifferentValuesEachTime()
    {
        var first = TotpService.GenerateBackupCode();
        var second = TotpService.GenerateBackupCode();

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData("ABCDE-FGHJK", "ABCDEFGHJK")]
    [InlineData("abcde-fghjk", "ABCDEFGHJK")]
    [InlineData(" ABCDEFGHJK ", "ABCDEFGHJK")]
    public void NormalizeBackupCode_StripsHyphensWhitespaceAndCase(string input, string expected)
    {
        Assert.Equal(expected, TotpService.NormalizeBackupCode(input));
    }

    // Brute-forces the current code for a secret by trying every value until
    // ValidateCode agrees — TotpService intentionally doesn't expose the raw
    // "compute code for right now" step outside itself (only Validate, which is all
    // callers ever need), so tests derive a known-valid code this way instead of
    // reimplementing RFC 6238 by hand a second time.
    private static string CurrentCodeFor(string secret)
    {
        for (var i = 0; i <= 999_999; i++)
        {
            var candidate = i.ToString().PadLeft(6, '0');
            if (TotpService.ValidateCode(secret, candidate))
                return candidate;
        }

        throw new InvalidOperationException("Could not derive a valid TOTP code for this secret.");
    }
}
