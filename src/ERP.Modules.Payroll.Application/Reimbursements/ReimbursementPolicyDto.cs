namespace ERP.Modules.Payroll.Application.Reimbursements;

public record ReimbursementPolicyDto(string Category, decimal AutoApproveLimit, decimal ReceiptRequiredAbove);
