using FluentValidation;

namespace ERP.Modules.HR.Application.Leave.UpdateLeavePolicy;

public class UpdateLeavePolicyCommandValidator : AbstractValidator<UpdateLeavePolicyCommand>
{
    public UpdateLeavePolicyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.AnnualDays).GreaterThanOrEqualTo(0).LessThanOrEqualTo(365);
        RuleFor(x => x.CarryForwardLimit).GreaterThanOrEqualTo(0).LessThanOrEqualTo(365);
    }
}
