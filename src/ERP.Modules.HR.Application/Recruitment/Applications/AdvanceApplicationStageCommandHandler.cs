using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class AdvanceApplicationStageCommandHandler : IRequestHandler<AdvanceApplicationStageCommand>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AdvanceApplicationStageCommandHandler(IJobApplicationRepository applicationRepository, IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AdvanceApplicationStageCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Application not found.");

        var stage = Enum.Parse<JobApplicationStage>(request.Stage, ignoreCase: true);
        application.AdvanceStage(stage, request.Notes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
