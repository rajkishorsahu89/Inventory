using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetClaimsForEmployee;

public record GetClaimsForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<ReimbursementClaimDto>>;
