using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetClaimsForEmployee;

public class GetClaimsForEmployeeQueryHandler : IRequestHandler<GetClaimsForEmployeeQuery, IReadOnlyList<ReimbursementClaimDto>>
{
    private readonly IReimbursementClaimReadService _readService;

    public GetClaimsForEmployeeQueryHandler(IReimbursementClaimReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ReimbursementClaimDto>> Handle(GetClaimsForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
