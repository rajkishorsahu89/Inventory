using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.GetCalibrationSessions;

public record GetCalibrationSessionsQuery : IRequest<IReadOnlyList<CalibrationSessionSummaryDto>>;
