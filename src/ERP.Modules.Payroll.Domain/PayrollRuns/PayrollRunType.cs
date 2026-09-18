namespace ERP.Modules.Payroll.Domain.PayrollRuns;

public enum PayrollRunType
{
    Regular,
    OffCycle,

    // A single-employee off-cycle run that nets out an offboarded employee's
    // outstanding loan, unused Earned leave, and gratuity in one final payslip.
    FinalSettlement
}
