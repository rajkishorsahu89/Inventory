namespace ERP.Modules.HR.Domain.BiometricDevices;

// One punch as reported by a vendor's own cloud API — shaped identically to what a
// push-mode device sends to DeviceAttendanceController, so both sources feed the
// exact same RecordDevicePunchCommand pipeline (fold logic, mapping resolution,
// punch-event logging) with no duplication.
public record VendorPunch(string DeviceUserId, DateTime PunchAt, string? DeviceEventId = null);
