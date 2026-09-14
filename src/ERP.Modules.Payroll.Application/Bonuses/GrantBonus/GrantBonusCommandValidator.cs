using FluentValidation;

namespace ERP.Modules.Payroll.Application.Bonuses.GrantBonus;

public class GrantBonusCommandValidator : AbstractValidator<GrantBonusCommand>
{
    public GrantBonusCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
