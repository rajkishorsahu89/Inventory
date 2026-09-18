using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class SubmitInterviewFeedbackCommandValidator : AbstractValidator<SubmitInterviewFeedbackCommand>
{
    public SubmitInterviewFeedbackCommandValidator()
    {
        RuleFor(x => x.InterviewId).NotEmpty();
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Feedback).NotEmpty().MaximumLength(2000);
    }
}
