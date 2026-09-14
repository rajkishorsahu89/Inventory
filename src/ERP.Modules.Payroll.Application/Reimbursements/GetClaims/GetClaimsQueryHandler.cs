using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetClaims;

public class GetClaimsQueryHandler : IRequestHandler<GetClaimsQuery, IReadOnlyList<ReimbursementClaimDto>>
{
    private readonly IReimbursementClaimReadService _readService;

    public GetClaimsQueryHandler(IReimbursementClaimReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ReimbursementClaimDto>> Handle(GetClaimsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
