using FluentValidation;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ExtendTrial;

public class ExtendTrialCommandValidator : AbstractValidator<ExtendTrialCommand>
{
    public ExtendTrialCommandValidator()
    {
        RuleFor(x => x.OrganisationId).NotEmpty();
        RuleFor(x => x.AdditionalDays).GreaterThan(0);
    }
}
