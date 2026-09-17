using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.GetReceiptsForClaim;

public record GetReceiptsForClaimQuery(Guid ClaimId) : IRequest<IReadOnlyList<ReimbursementReceiptDto>>;
