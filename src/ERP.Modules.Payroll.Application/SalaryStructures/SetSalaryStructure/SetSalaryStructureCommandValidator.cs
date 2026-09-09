using FluentValidation;

namespace ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;

public class SetSalaryStructureCommandValidator : AbstractValidator<SetSalaryStructureCommand>
{
    public SetSalaryStructureCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Basic).GreaterThan(0);
        RuleFor(x => x.Hra).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SpecialAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EffectiveFrom).NotEmpty();
    }
}
