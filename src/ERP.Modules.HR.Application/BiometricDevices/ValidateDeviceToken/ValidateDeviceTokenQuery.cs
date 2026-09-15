using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.ValidateDeviceToken;

// TokenHash, never the raw token — the caller (DeviceTokenAuthenticationHandler)
// hashes it before this ever leaves ERP.Api, so the raw value never enters the
// Application/Domain layers or any MediatR pipeline logging on this path.
public record ValidateDeviceTokenQuery(string TokenHash) : IRequest<DeviceIdentityDto?>;
