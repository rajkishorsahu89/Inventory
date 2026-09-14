using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

// EmployeeIds is only meaningful for an off-cycle run — when set, exactly those
// employees are processed regardless of Status == "Active" (so an already-
// offboarded employee can get a final-settlement run); a Regular run always
// processes every active employee and ignores it.
public record RunPayrollCommand(
    int PayPeriodMonth,
    int PayPeriodYear,
    PayrollRunType RunType = PayrollRunType.Regular,
    string? Reason = null,
    List<Guid>? EmployeeIds = null) : IRequest<Guid>;
