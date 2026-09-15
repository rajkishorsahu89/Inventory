namespace ERP.Modules.HR.Application.BiometricDevices.ValidateDeviceToken;

public record DeviceIdentityDto(Guid DeviceId, Guid TenantId, bool IsEnabled);
