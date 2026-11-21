using FluentValidation;

namespace ERP.Modules.HR.Application.Employees.NoticePeriod;

public class StartNoticePeriodCommandValidator : AbstractValidator<StartNoticePeriodCommand>
{
    public StartNoticePeriodCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.NoticePeriodDays).GreaterThanOrEqualTo(0);
    }
}
