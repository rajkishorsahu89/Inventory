using FluentValidation;

namespace ERP.Modules.HR.Application.Shifts.CreateShift;

public class CreateShiftCommandValidator : AbstractValidator<CreateShiftCommand>
{
    public CreateShiftCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.GraceMinutes).GreaterThanOrEqualTo(0);
    }
}
