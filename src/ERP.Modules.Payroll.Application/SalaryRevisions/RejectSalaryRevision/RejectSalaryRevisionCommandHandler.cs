using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.RejectSalaryRevision;

public class RejectSalaryRevisionCommandHandler : IRequestHandler<RejectSalaryRevisionCommand>
{
    private readonly ISalaryRevisionRequestRepository _revisionRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectSalaryRevisionCommandHandler(
        ISalaryRevisionRequestRepository revisionRepository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _revisionRepository = revisionRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var revision = await _revisionRepository.GetById(request.RequestId, cancellationToken)
            ?? throw new DomainException("Salary revision request not found.");

        revision.Reject(_currentUserContext.UserId, request.RejectionReason);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
