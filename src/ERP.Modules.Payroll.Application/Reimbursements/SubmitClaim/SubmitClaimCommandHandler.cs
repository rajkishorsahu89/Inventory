using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.SubmitClaim;

public class SubmitClaimCommandHandler : IRequestHandler<SubmitClaimCommand, Guid>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly IReimbursementPolicyRepository _policyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitClaimCommandHandler(
        IReimbursementClaimRepository claimRepository,
        IReimbursementPolicyRepository policyRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _policyRepository = policyRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SubmitClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = ReimbursementClaim.Submit(
            _tenantContext.TenantId, request.EmployeeId, request.Category, request.Amount, request.ClaimDate, request.Description);

        var policy = await _policyRepository.GetByCategory(_tenantContext.TenantId, request.Category, cancellationToken);
        if (policy is not null && policy.AutoApproveLimit > 0 && request.Amount <= policy.AutoApproveLimit)
            claim.AutoApprove();

        await _claimRepository.Add(claim, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return claim.Id;
    }
}
