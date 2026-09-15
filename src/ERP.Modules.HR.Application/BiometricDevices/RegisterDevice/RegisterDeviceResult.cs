namespace ERP.Modules.HR.Application.BiometricDevices.RegisterDevice;

// RawToken is shown to the admin exactly once — this result is the only place it
// ever leaves the server. No query ever returns it again.
public record RegisterDeviceResult(Guid Id, string RawToken);
