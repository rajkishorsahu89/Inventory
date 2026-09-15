namespace ERP.Modules.HR.Application.BiometricDevices.PullSync;

public record PullSyncResult(bool Connected, int PunchesRecorded, string? Message);
