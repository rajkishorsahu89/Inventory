using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.SetVendorApiCredential;

// Raw plaintext in, encrypted before it touches the domain entity — null clears
// the stored credential (e.g. an admin switching the device off Scheduled Pull).
public record SetVendorApiCredentialCommand(Guid Id, string? VendorApiCredential) : IRequest;
