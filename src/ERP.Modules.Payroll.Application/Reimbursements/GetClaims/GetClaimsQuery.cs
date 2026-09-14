using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetClaims;

public record GetClaimsQuery : IRequest<IReadOnlyList<ReimbursementClaimDto>>;
