using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Training;
using MediatR;

namespace ERP.Modules.HR.Application.Training.ArchiveTraining;

public class ArchiveTrainingCommandHandler : IRequestHandler<ArchiveTrainingCommand>
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ArchiveTrainingCommandHandler(ITrainingRepository trainingRepository, IUnitOfWork unitOfWork)
    {
        _trainingRepository = trainingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ArchiveTrainingCommand request, CancellationToken cancellationToken)
    {
        var training = await _trainingRepository.GetById(request.TrainingId, cancellationToken)
            ?? throw new DomainException("Training not found.");
        training.Archive();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
