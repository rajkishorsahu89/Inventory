using FluentValidation;

namespace ERP.Modules.Benefits.Application.EsiProfiles.EnrolInEsi;

public class EnrolInEsiCommandValidator : AbstractValidator<EnrolInEsiCommand>
{
    public EnrolInEsiCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.EsiNumber).NotEmpty().MaximumLength(17);
        RuleFor(x => x.EffectiveFrom).NotEmpty();
    }
}
