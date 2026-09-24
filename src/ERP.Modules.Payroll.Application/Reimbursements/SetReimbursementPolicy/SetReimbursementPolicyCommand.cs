using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.SetReimbursementPolicy;

public record SetReimbursementPolicyCommand(string Category, decimal AutoApproveLimit, decimal ReceiptRequiredAbove) : IRequest;
