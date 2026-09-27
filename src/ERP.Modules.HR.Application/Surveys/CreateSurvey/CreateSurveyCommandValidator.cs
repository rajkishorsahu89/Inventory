using FluentValidation;

namespace ERP.Modules.HR.Application.Surveys.CreateSurvey;

public class CreateSurveyCommandValidator : AbstractValidator<CreateSurveyCommand>
{
    public CreateSurveyCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Question).MaximumLength(500);
        RuleFor(x => x.ScheduledCloseDate)
            .GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Scheduled close date must be in the future.")
            .When(x => x.ScheduledCloseDate is not null);
    }
}
