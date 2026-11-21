using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Calibration.SaveCalibrationEntries;

public class SaveCalibrationEntriesCommandHandler : IRequestHandler<SaveCalibrationEntriesCommand>
{
    private readonly ICalibrationSessionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public SaveCalibrationEntriesCommandHandler(ICalibrationSessionRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SaveCalibrationEntriesCommand request, CancellationToken cancellationToken)
    {
        var session = await _repository.GetByIdAsync(request.SessionId, cancellationToken)
            ?? throw new DomainException("Calibration session not found.");

        foreach (var entry in request.Entries)
            session.UpsertEntry(entry.EmployeeId, entry.OriginalRating, entry.CalibratedRating, entry.Notes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
