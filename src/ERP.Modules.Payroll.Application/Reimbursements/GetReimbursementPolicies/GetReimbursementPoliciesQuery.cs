using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetReimbursementPolicies;

public record GetReimbursementPoliciesQuery : IRequest<IReadOnlyList<ReimbursementPolicyDto>>;
