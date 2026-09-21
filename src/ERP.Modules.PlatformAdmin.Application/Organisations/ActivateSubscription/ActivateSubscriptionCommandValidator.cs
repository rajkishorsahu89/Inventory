using FluentValidation;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ActivateSubscription;

public class ActivateSubscriptionCommandValidator : AbstractValidator<ActivateSubscriptionCommand>
{
    public ActivateSubscriptionCommandValidator()
    {
        RuleFor(x => x.OrganisationId).NotEmpty();
    }
}
