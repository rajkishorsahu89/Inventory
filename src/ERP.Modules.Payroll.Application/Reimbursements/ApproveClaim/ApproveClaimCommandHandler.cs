using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.ApproveClaim;

public class ApproveClaimCommandHandler : IRequestHandler<ApproveClaimCommand>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IReimbursementPolicyRepository _policyRepository;
    private readonly IReimbursementReceiptRepository _receiptRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveClaimCommandHandler(
        IReimbursementClaimRepository claimRepository,
        IReimbursementPolicyRepository policyRepository,
        IReimbursementReceiptRepository receiptRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _policyRepository = policyRepository;
        _receiptRepository = receiptRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApproveClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetById(request.ClaimId, cancellationToken)
            ?? throw new DomainException("Claim not found.");

        var policy = await _policyRepository.GetByCategory(_tenantContext.TenantId, claim.Category, cancellationToken);
        if (policy is not null && policy.RequiresReceiptFor(claim.Amount))
        {
            var receipts = await _receiptRepository.GetByClaimId(claim.Id, cancellationToken);
            if (receipts.Count == 0)
                throw new DomainException("This claim needs at least one receipt attached before it can be approved.");
        }

        claim.Approve(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
