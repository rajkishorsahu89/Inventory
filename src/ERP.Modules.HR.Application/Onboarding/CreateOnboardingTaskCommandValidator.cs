using ERP.Modules.HR.Domain.Onboarding;
using FluentValidation;

namespace ERP.Modules.HR.Application.Onboarding;

public class CreateOnboardingTaskCommandValidator : AbstractValidator<CreateOnboardingTaskCommand>
{
    public CreateOnboardingTaskCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).IsEnumName(typeof(OnboardingTaskCategory), caseSensitive: false);
    }
}
