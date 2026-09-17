namespace ERP.Modules.HR.Domain.BiometricDevices;

// A lightweight cross-layer aggregate, not an entity — one distinct DeviceUserId
// seen on unmapped punches for a device, with how often and how recently. Same
// "plain record, not an entity" pattern as Payroll's PayrollItemFinancialYearTotals.
public record UnmappedDeviceUserIdSummary(string DeviceUserId, int Count, DateTime LastSeenAt);
