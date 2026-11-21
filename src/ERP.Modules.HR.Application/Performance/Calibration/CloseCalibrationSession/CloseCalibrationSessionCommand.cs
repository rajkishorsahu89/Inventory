using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.CloseCalibrationSession;

public record CloseCalibrationSessionCommand(Guid SessionId) : IRequest;
