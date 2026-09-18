using FluentValidation;

namespace ERP.Modules.Benefits.Application.InsurancePlans.CreatePlan;

public class CreatePlanCommandValidator : AbstractValidator<CreatePlanCommand>
{
    public CreatePlanCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Provider).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.CoverageAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MonthlyPremium).GreaterThanOrEqualTo(0);
    }
}
