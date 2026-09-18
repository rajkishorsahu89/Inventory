using FluentValidation;

namespace ERP.Modules.HR.Application.Shifts.UpdateShift;

public class UpdateShiftCommandValidator : AbstractValidator<UpdateShiftCommand>
{
    public UpdateShiftCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.GraceMinutes).GreaterThanOrEqualTo(0);
    }
}
