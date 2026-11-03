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
    public decimal LtaAllowance { get; private set; }
    public decimal MobileAllowance { get; private set; }
    public decimal PetrolAllowance { get; private set; }
    public decimal DriverAllowance { get; private set; }
    public decimal ProfessionalImprovementAllowance { get; private set; }
    public decimal InternetAllowance { get; private set; }
    public decimal MealAllowance { get; private set; }

    public decimal GrossPay { get; private set; }
    public decimal PfWage { get; private set; }
    public decimal PfEmployeeContribution { get; private set; }
    public decimal PfEmployerContribution { get; private set; }
    public decimal PensionContribution { get; private set; }
    public decimal EdliContribution { get; private set; }
    public decimal EsiEmployeeDeduction { get; private set; }
    public decimal EsiEmployerContribution { get; private set; }
    public decimal TaxDeducted { get; private set; }
    public decimal ProfessionalTaxDeducted { get; private set; }
    public decimal LoanDeduction { get; private set; }
    public Guid? LoanId { get; private set; }
    public decimal ReimbursementAmount { get; private set; }
    public decimal BonusAmount { get; private set; }

    // Final-settlement-only figures (Payment of Gratuity Act, 1972 and unused
    // Earned leave encashed at exit) — zero on every ordinary run. Non-taxable
    // here, added post-tax like ReimbursementAmount: gratuity is exempt up to its
    // own statutory cap (Sec 10(10)), and while leave encashment's real exemption
    // is more nuanced (Sec 10(10AA), capped and condition-dependent), it's
    // simplified to fully non-taxable here — needs CA review before relying on it,
    // same disclaimer EsiCalculationService/GratuityCalculationService already use.
    public decimal GratuityAmount { get; private set; }
    public decimal LeaveEncashmentAmount { get; private set; }

    // Loss of Pay — absent working days and the corresponding deduction.
    public int LopDays { get; private set; }
    public decimal LopDeduction { get; private set; }

    public decimal NetPay { get; private set; }

    private PayrollItem()
    {
        // EF Core
    }

    // The actual PF/ESI/tax figures are computed in Application (orchestrating the
    // Benefits and Tax modules' calculation services, §2.1) — Domain can't reach
    // those directly without depending on another module's Infrastructure. This
    // factory just enforces that whatever Application computed is internally
    // consistent before it's ever persisted.
    internal static PayrollItem Create(Guid payrollRunId, PayrollItemInput input)
    {
        var netPay = input.GrossPay + input.BonusAmount - input.PfEmployeeContribution - input.EsiEmployeeDeduction
            - input.TaxDeducted - input.ProfessionalTaxDeducted - input.LoanDeduction - input.LopDeduction
            + input.ReimbursementAmount + input.GratuityAmount + input.LeaveEncashmentAmount;

        if (netPay < 0)
            throw new DomainException($"Net pay for employee {input.EmployeeId} cannot be negative (deductions exceed gross pay).");

        return new PayrollItem
        {
            Id = Guid.NewGuid(),
            PayrollRunId = payrollRunId,
            EmployeeId = input.EmployeeId,
            Basic = input.Basic,
            Hra = input.Hra,
            SpecialAllowance = input.SpecialAllowance,
            LtaAllowance = input.LtaAllowance,
            MobileAllowance = input.MobileAllowance,
            PetrolAllowance = input.PetrolAllowance,
            DriverAllowance = input.DriverAllowance,
            ProfessionalImprovementAllowance = input.ProfessionalImprovementAllowance,
            InternetAllowance = input.InternetAllowance,
            MealAllowance = input.MealAllowance,
            GrossPay = input.GrossPay,
            PfWage = input.PfWage,
            PfEmployeeContribution = input.PfEmployeeContribution,
            PfEmployerContribution = input.PfEmployerContribution,
            PensionContribution = input.PensionContribution,
            EdliContribution = input.EdliContribution,
            EsiEmployeeDeduction = input.EsiEmployeeDeduction,
            EsiEmployerContribution = input.EsiEmployerContribution,
            TaxDeducted = input.TaxDeducted,
            ProfessionalTaxDeducted = input.ProfessionalTaxDeducted,
            LoanDeduction = input.LoanDeduction,
            LoanId = input.LoanId,
            ReimbursementAmount = input.ReimbursementAmount,
            BonusAmount = input.BonusAmount,
            GratuityAmount = input.GratuityAmount,
            LeaveEncashmentAmount = input.LeaveEncashmentAmount,
            LopDays = input.LopDays,
            LopDeduction = input.LopDeduction,
            NetPay = netPay
        };
    }
}
