using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.ApproveClaim;

public class ApproveClaimCommandHandler : IRequestHandler<ApproveClaimCommand>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveClaimCommandHandler(IReimbursementClaimRepository claimRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApproveClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetById(request.ClaimId, cancellationToken)
            ?? throw new DomainException("Claim not found.");

        claim.Approve(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
