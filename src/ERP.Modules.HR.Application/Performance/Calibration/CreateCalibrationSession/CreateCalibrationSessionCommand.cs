using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.CreateCalibrationSession;

public record CreateCalibrationSessionCommand(
    string Title,
    DateOnly PeriodStart,
    DateOnly PeriodEnd) : IRequest<Guid>;
