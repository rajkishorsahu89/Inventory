namespace ERP.Modules.Payroll.Application.Reimbursements;

public record ReimbursementClaimDto(
    Guid Id,
    Guid EmployeeId,
    string Category,
    decimal Amount,
    DateOnly ClaimDate,
    string Description,
    string Status,
    DateTime RequestedAt,
    bool AutoApproved,
    int ReceiptCount);
