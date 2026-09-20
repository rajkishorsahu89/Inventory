using ERP.BuildingBlocks.MultiTenancy;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetReimbursementPolicies;

public class GetReimbursementPoliciesQueryHandler : IRequestHandler<GetReimbursementPoliciesQuery, IReadOnlyList<ReimbursementPolicyDto>>
{
    private readonly IReimbursementPolicyReadService _readService;
    private readonly ITenantContext _tenantContext;

    public GetReimbursementPoliciesQueryHandler(IReimbursementPolicyReadService readService, ITenantContext tenantContext)
    {
        _readService = readService;
        _tenantContext = tenantContext;
    }

    public Task<IReadOnlyList<ReimbursementPolicyDto>> Handle(GetReimbursementPoliciesQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(_tenantContext.TenantId, cancellationToken);
}
