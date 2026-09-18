using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

// EmployeeIds is only meaningful for an off-cycle or final-settlement run — when
// set, exactly those employees are processed regardless of Status == "Active"
// (so an already-offboarded employee can get a final-settlement run); a Regular
// run always processes every active employee and ignores it. AsOfDate is only
// meaningful for FinalSettlement — gratuity's tenure calculation and the leave
// balance's year both need a real date, not "now" (this run is often created some
// time after the employee's actual last working day).
public record RunPayrollCommand(
    int PayPeriodMonth,
    int PayPeriodYear,
    PayrollRunType RunType = PayrollRunType.Regular,
    string? Reason = null,
    List<Guid>? EmployeeIds = null,
    DateOnly? AsOfDate = null) : IRequest<Guid>;
