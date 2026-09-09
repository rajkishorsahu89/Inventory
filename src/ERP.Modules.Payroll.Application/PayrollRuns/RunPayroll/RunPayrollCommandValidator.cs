using FluentValidation;

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

public class RunPayrollCommandValidator : AbstractValidator<RunPayrollCommand>
{
    public RunPayrollCommandValidator()
    {
        RuleFor(x => x.PayPeriodMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.PayPeriodYear).InclusiveBetween(2000, 2100);
    }
}
