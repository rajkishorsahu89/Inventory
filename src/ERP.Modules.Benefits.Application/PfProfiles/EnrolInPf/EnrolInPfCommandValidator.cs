using FluentValidation;

namespace ERP.Modules.Benefits.Application.PfProfiles.EnrolInPf;

public class EnrolInPfCommandValidator : AbstractValidator<EnrolInPfCommand>
{
    public EnrolInPfCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Uan).NotEmpty().Length(12).WithMessage("UAN must be 12 digits.");
        RuleFor(x => x.VoluntaryPfPercentage).InclusiveBetween(0, 100);
        RuleFor(x => x.EffectiveFrom).NotEmpty();
    }
}
