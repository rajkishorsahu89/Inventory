using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.RejectClaim;

public record RejectClaimCommand(Guid ClaimId) : IRequest;
