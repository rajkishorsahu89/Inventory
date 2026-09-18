using ERP.Modules.HR.Domain.Offboarding;
using FluentValidation;

namespace ERP.Modules.HR.Application.Offboarding;

public class CreateOffboardingTaskCommandValidator : AbstractValidator<CreateOffboardingTaskCommand>
{
    public CreateOffboardingTaskCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).IsEnumName(typeof(OffboardingTaskCategory), caseSensitive: false);
    }
}
