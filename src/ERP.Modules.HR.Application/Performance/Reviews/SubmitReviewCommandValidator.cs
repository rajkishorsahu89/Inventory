using FluentValidation;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public class SubmitReviewCommandValidator : AbstractValidator<SubmitReviewCommand>
{
    public SubmitReviewCommandValidator()
    {
        RuleFor(x => x.OverallRating).InclusiveBetween(1, 5);
        RuleFor(x => x.ManagerComments).NotEmpty().MaximumLength(4000);
    }
}
