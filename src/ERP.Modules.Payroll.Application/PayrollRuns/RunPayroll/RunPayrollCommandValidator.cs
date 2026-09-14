using ERP.Modules.Payroll.Domain.PayrollRuns;
using FluentValidation;

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

public class RunPayrollCommandValidator : AbstractValidator<RunPayrollCommand>
{
    public RunPayrollCommandValidator()
    {
        RuleFor(x => x.PayPeriodMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.PayPeriodYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Reason).NotEmpty().When(x => x.RunType == PayrollRunType.OffCycle);
    }
}
