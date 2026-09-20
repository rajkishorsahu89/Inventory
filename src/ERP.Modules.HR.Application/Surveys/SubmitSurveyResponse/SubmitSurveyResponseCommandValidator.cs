using FluentValidation;

namespace ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse;

public class SubmitSurveyResponseCommandValidator : AbstractValidator<SubmitSurveyResponseCommand>
{
    public SubmitSurveyResponseCommandValidator()
    {
        RuleFor(x => x.SurveyId).NotEmpty();
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Score).InclusiveBetween(0, 10);
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}
