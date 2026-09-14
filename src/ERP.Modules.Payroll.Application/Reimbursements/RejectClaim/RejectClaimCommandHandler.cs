using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.RejectClaim;

public class RejectClaimCommandHandler : IRequestHandler<RejectClaimCommand>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectClaimCommandHandler(IReimbursementClaimRepository claimRepository, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetById(request.ClaimId, cancellationToken)
            ?? throw new DomainException("Claim not found.");

        claim.Reject(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
