using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;
using ERP.Modules.Payroll.Domain.SalaryRevisions;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.ApproveSalaryRevision;

public class ApproveSalaryRevisionCommandHandler : IRequestHandler<ApproveSalaryRevisionCommand>
{
    private readonly ISalaryRevisionRequestRepository _revisionRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;

    public ApproveSalaryRevisionCommandHandler(
        ISalaryRevisionRequestRepository revisionRepository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork,
        IMediator mediator)
    {
        _revisionRepository = revisionRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
    }

    public async Task Handle(ApproveSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var revision = await _revisionRepository.GetById(request.RequestId, cancellationToken)
            ?? throw new DomainException("Salary revision request not found.");

        // Validate the pending-state guard before creating the structure, so a
        // request that's already been decided fails fast without ever reaching
        // SetSalaryStructureCommand's own duplicate-effective-date check.
        revision.Approve(_currentUserContext.UserId);

        // Reuses the same creation path SalaryStructuresController's direct "Set"
        // action uses — approval is the one place a revision actually becomes a
        // SalaryStructure row, so there's exactly one way that ever happens.
        await _mediator.Send(
            new SetSalaryStructureCommand(revision.EmployeeId, revision.ProposedBasic, revision.ProposedHra, revision.ProposedSpecialAllowance, revision.EffectiveFrom),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
