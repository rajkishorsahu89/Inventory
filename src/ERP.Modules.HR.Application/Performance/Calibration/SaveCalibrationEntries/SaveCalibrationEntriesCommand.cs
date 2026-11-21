using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.SaveCalibrationEntries;

public record CalibrationEntryInput(
    Guid EmployeeId,
    decimal OriginalRating,
    decimal CalibratedRating,
    string? Notes);

public record SaveCalibrationEntriesCommand(
    Guid SessionId,
    IReadOnlyList<CalibrationEntryInput> Entries) : IRequest;
