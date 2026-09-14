using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.SubmitClaim;

public class SubmitClaimCommandHandler : IRequestHandler<SubmitClaimCommand, Guid>
{
    private readonly IReimbursementClaimRepository _claimRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitClaimCommandHandler(IReimbursementClaimRepository claimRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _claimRepository = claimRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SubmitClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = ReimbursementClaim.Submit(
            _tenantContext.TenantId, request.EmployeeId, request.Category, request.Amount, request.ClaimDate, request.Description);

        await _claimRepository.Add(claim, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return claim.Id;
    }
}
