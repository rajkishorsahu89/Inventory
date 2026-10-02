using FluentValidation;

namespace ERP.Modules.HR.Application.Surveys.SubmitSurveyResponse;

public class SubmitSurveyResponseCommandValidator : AbstractValidator<SubmitSurveyResponseCommand>
{
    public SubmitSurveyResponseCommandValidator()
    {
        RuleFor(x => x.SurveyId).NotEmpty();
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Comment).MaximumLength(1000);

        When(x => x.Answers is { Count: > 0 }, () =>
        {
            RuleForEach(x => x.Answers).ChildRules(answer =>
            {
                answer.RuleFor(a => a.QuestionId).NotEmpty();
                answer.RuleFor(a => a.Score).InclusiveBetween(0, 10);
            });
        }).Otherwise(() =>
        {
            RuleFor(x => x.Score).NotNull().InclusiveBetween(0, 10);
        });
    }
}
