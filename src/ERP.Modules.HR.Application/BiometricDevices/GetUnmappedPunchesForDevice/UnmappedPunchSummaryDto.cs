namespace ERP.Modules.HR.Application.BiometricDevices.GetUnmappedPunchesForDevice;

public record UnmappedPunchSummaryDto(string DeviceUserId, int Count, DateTime LastSeenAt);
