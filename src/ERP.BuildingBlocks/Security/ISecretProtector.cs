namespace ERP.BuildingBlocks.Security;

// Encrypts a secret at rest so it can be decrypted and reused later — e.g. a
// vendor API credential we need to present when calling out to a biometric
// provider's own cloud API for scheduled-pull sync. The opposite need from
// DeviceToken's one-way hash (BuildingBlocks/Devices/), which we only ever
// compare, never retrieve: a device token authenticates an inbound caller, a
// vendor credential is one we send outbound ourselves.
public interface ISecretProtector
{
    string Protect(string plaintext);
    string Unprotect(string protectedText);
}
