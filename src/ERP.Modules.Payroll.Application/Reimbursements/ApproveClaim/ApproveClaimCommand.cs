using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.ApproveClaim;

public record ApproveClaimCommand(Guid ClaimId) : IRequest;
