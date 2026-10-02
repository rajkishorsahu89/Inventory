using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Training;
using MediatR;

namespace ERP.Modules.HR.Application.Training.CreateTraining;

public class CreateTrainingCommandHandler : IRequestHandler<CreateTrainingCommand, Guid>
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTrainingCommandHandler(ITrainingRepository trainingRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _trainingRepository = trainingRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateTrainingCommand request, CancellationToken cancellationToken)
    {
        var training = Domain.Training.Training.Create(
            _tenantContext.TenantId,
            request.Title,
            request.Description,
            request.Category,
            request.DurationHours,
            request.ScheduledDate);

        await _trainingRepository.Add(training, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return training.Id;
    }
}
