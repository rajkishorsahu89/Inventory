namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// Replaces AddItem's growing positional-argument list — new payroll add-ons (loans,
// reimbursements, bonuses) extend this record with an optional, defaulted property
// instead of changing every existing call site's argument order.
public record PayrollItemInput
{
    public required Guid EmployeeId { get; init; }
    public required decimal Basic { get; init; }
    public required decimal Hra { get; init; }
    public required decimal SpecialAllowance { get; init; }
    public required decimal GrossPay { get; init; }
    public required decimal PfEmployeeContribution { get; init; }
    public required decimal PfEmployerContribution { get; init; }
    public required decimal PensionContribution { get; init; }
    public required decimal TaxDeducted { get; init; }
}
