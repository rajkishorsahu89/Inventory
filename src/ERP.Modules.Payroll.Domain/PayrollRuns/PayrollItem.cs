using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// Child of the PayrollRun aggregate — reachable only through it, so no TenantId of
// its own (matches RolePermission/UserRole's pattern, §6 Platform module).
public class PayrollItem
{
    public Guid Id { get; private set; }
    public Guid PayrollRunId { get; private set; }
    public Guid EmployeeId { get; private set; }

    // Snapshotted from the employee's SalaryStructure at the moment this item was
    // created, not re-derived from it later — a payslip must keep showing what was
    // actually paid even if the employee's salary structure changes afterwards.
    public decimal Basic { get; private set; }
    public decimal Hra { get; private set; }
    public decimal SpecialAllowance { get; private set; }

    public decimal GrossPay { get; private set; }
    public decimal PfEmployeeContribution { get; private set; }
    public decimal PfEmployerContribution { get; private set; }
    public decimal PensionContribution { get; private set; }
    public decimal TaxDeducted { get; private set; }
    public decimal NetPay { get; private set; }

    private PayrollItem()
    {
        // EF Core
    }

    // The actual PF/tax figures are computed in Application (orchestrating the
    // Benefits and Tax modules' calculation services, §2.1) — Domain can't reach
    // those directly without depending on another module's Infrastructure. This
    // factory just enforces that whatever Application computed is internally
    // consistent before it's ever persisted.
    internal static PayrollItem Create(
        Guid payrollRunId,
        Guid employeeId,
        decimal basic,
        decimal hra,
        decimal specialAllowance,
        decimal grossPay,
        decimal pfEmployeeContribution,
        decimal pfEmployerContribution,
        decimal pensionContribution,
        decimal taxDeducted)
    {
        var netPay = grossPay - pfEmployeeContribution - taxDeducted;

        if (netPay < 0)
            throw new DomainException($"Net pay for employee {employeeId} cannot be negative (deductions exceed gross pay).");

        return new PayrollItem
        {
            Id = Guid.NewGuid(),
            PayrollRunId = payrollRunId,
            EmployeeId = employeeId,
            Basic = basic,
            Hra = hra,
            SpecialAllowance = specialAllowance,
            GrossPay = grossPay,
            PfEmployeeContribution = pfEmployeeContribution,
            PfEmployerContribution = pfEmployerContribution,
            PensionContribution = pensionContribution,
            TaxDeducted = taxDeducted,
            NetPay = netPay
        };
    }
}
