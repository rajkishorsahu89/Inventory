using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetPendingClaims;

public record GetPendingClaimsQuery : IRequest<IReadOnlyList<ReimbursementClaimDto>>;
