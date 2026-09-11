using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class RejectApplicationCommandHandler : IRequestHandler<RejectApplicationCommand>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RejectApplicationCommandHandler(IJobApplicationRepository applicationRepository, IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Application not found.");

        application.Reject(request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
