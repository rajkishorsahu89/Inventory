using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetPendingClaims;

public class GetPendingClaimsQueryHandler : IRequestHandler<GetPendingClaimsQuery, IReadOnlyList<ReimbursementClaimDto>>
{
    private readonly IReimbursementClaimReadService _readService;

    public GetPendingClaimsQueryHandler(IReimbursementClaimReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ReimbursementClaimDto>> Handle(GetPendingClaimsQuery request, CancellationToken cancellationToken)
        => _readService.GetPending(cancellationToken);
}
