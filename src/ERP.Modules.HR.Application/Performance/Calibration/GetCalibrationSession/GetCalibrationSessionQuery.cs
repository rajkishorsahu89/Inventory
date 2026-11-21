using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.GetCalibrationSession;

public record GetCalibrationSessionQuery(Guid SessionId) : IRequest<CalibrationSessionDto?>;
