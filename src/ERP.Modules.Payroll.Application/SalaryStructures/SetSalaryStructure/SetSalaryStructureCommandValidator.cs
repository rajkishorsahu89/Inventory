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
        RuleFor(x => x.LtaAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MobileAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PetrolAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DriverAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ProfessionalImprovementAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.InternetAllowance).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MealAllowance).Must(v => v == 0 || v == 1500 || v == 3000 || v == 4500)
            .WithMessage("Meal allowance must be 0, 1500, 3000, or 4500.");
    }
}
