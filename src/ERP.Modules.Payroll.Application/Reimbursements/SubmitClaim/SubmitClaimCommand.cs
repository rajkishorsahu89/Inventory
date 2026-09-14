using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.SubmitClaim;

public record SubmitClaimCommand(
    Guid EmployeeId, ReimbursementCategory Category, decimal Amount, DateOnly ClaimDate, string Description) : IRequest<Guid>;
