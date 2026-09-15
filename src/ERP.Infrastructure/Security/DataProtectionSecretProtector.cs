using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.DataProtection;

namespace ERP.Infrastructure.Security;

public class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(IDataProtectionProvider provider)
    {
        // A named, purpose-specific protector — its ciphertext can only be
        // unprotected by a protector created with this exact same purpose string,
        // so a vendor credential can never be accidentally decrypted by some other
        // feature that later also happens to use ISecretProtector.
        _protector = provider.CreateProtector("ERP.BiometricDevices.VendorApiCredential");
    }

    public string Protect(string plaintext) => _protector.Protect(plaintext);

    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
}
