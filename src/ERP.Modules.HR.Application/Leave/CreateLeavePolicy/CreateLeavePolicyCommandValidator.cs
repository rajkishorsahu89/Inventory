using FluentValidation;

namespace ERP.Modules.HR.Application.Leave.CreateLeavePolicy;

public class CreateLeavePolicyCommandValidator : AbstractValidator<CreateLeavePolicyCommand>
{
    public CreateLeavePolicyCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9]+$")
            .WithMessage("Code must be a single word of letters and numbers only (no spaces).");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.AnnualDays).GreaterThanOrEqualTo(0).LessThanOrEqualTo(365);
        RuleFor(x => x.CarryForwardLimit).GreaterThanOrEqualTo(0).LessThanOrEqualTo(365);
    }
}
