using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.CloseCalibrationSession;

public class CloseCalibrationSessionCommandHandler : IRequestHandler<CloseCalibrationSessionCommand>
{
    private readonly ICalibrationSessionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CloseCalibrationSessionCommandHandler(ICalibrationSessionRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CloseCalibrationSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _repository.GetByIdAsync(request.SessionId, cancellationToken)
            ?? throw new DomainException("Calibration session not found.");
        session.Close();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
