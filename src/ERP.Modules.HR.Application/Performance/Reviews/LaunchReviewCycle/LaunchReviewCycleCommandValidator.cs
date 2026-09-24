using FluentValidation;

namespace ERP.Modules.HR.Application.Performance.Reviews.LaunchReviewCycle;

public class LaunchReviewCycleCommandValidator : AbstractValidator<LaunchReviewCycleCommand>
{
    public LaunchReviewCycleCommandValidator()
    {
        RuleFor(x => x.PeriodEnd).GreaterThanOrEqualTo(x => x.PeriodStart)
            .WithMessage("Review period end cannot be before its start.");
    }
}
