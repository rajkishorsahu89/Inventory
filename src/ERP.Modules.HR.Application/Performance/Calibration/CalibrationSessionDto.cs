namespace ERP.Modules.HR.Application.Performance.Calibration;

public record CalibrationEntryDto(
    Guid EmployeeId,
    string EmployeeName,
    decimal OriginalRating,
    decimal CalibratedRating,
    string? Notes);

public record CalibrationSessionDto(
    Guid Id,
    string Title,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    string Status,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    IReadOnlyList<CalibrationEntryDto> Entries);

public record CalibrationSessionSummaryDto(
    Guid Id,
    string Title,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    string Status,
    int EntryCount,
    DateTime CreatedAt);
