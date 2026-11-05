using FluentValidation;

namespace ERP.Modules.HR.Application.Recruitment.Interviews;

public class SubmitInterviewFeedbackCommandValidator : AbstractValidator<SubmitInterviewFeedbackCommand>
{
    public SubmitInterviewFeedbackCommandValidator()
    {
        RuleFor(x => x.InterviewId).NotEmpty();
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Feedback).NotEmpty().MaximumLength(2000);
        When(x => x.TechnicalRating.HasValue, () => RuleFor(x => x.TechnicalRating!.Value).InclusiveBetween(1, 5));
        When(x => x.CommunicationRating.HasValue, () => RuleFor(x => x.CommunicationRating!.Value).InclusiveBetween(1, 5));
        When(x => x.ProblemSolvingRating.HasValue, () => RuleFor(x => x.ProblemSolvingRating!.Value).InclusiveBetween(1, 5));
        When(x => x.CultureFitRating.HasValue, () => RuleFor(x => x.CultureFitRating!.Value).InclusiveBetween(1, 5));
    }
}
