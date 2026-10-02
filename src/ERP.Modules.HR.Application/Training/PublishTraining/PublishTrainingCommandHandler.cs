using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Training;
using MediatR;

namespace ERP.Modules.HR.Application.Training.PublishTraining;

public class PublishTrainingCommandHandler : IRequestHandler<PublishTrainingCommand>
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PublishTrainingCommandHandler(ITrainingRepository trainingRepository, IUnitOfWork unitOfWork)
    {
        _trainingRepository = trainingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(PublishTrainingCommand request, CancellationToken cancellationToken)
    {
        var training = await _trainingRepository.GetById(request.TrainingId, cancellationToken)
            ?? throw new DomainException("Training not found.");
        training.Publish();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
