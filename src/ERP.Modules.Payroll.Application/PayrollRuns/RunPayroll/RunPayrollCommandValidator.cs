using ERP.Modules.Payroll.Domain.PayrollRuns;
using FluentValidation;

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

public class RunPayrollCommandValidator : AbstractValidator<RunPayrollCommand>
{
    public RunPayrollCommandValidator()
    {
        RuleFor(x => x.PayPeriodMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.PayPeriodYear).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Reason).NotEmpty().When(x => x.RunType != PayrollRunType.Regular);

        RuleFor(x => x.AsOfDate).NotNull()
            .WithMessage("An as-of date is required for a final settlement run.")
            .When(x => x.RunType == PayrollRunType.FinalSettlement);

        RuleFor(x => x.EmployeeIds)
            .Must(ids => ids is { Count: 1 })
            .WithMessage("A final settlement run must specify exactly one employee.")
            .When(x => x.RunType == PayrollRunType.FinalSettlement);
    }
}
