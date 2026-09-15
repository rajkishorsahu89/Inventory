namespace ERP.Modules.HR.Application.BiometricDevices.GetMappingsForDevice;

public record EmployeeDeviceMappingDto(Guid Id, Guid EmployeeId, string DeviceUserId);
