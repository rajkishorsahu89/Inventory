using FluentValidation;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.CancelSubscription;

public class CancelSubscriptionCommandValidator : AbstractValidator<CancelSubscriptionCommand>
{
    public CancelSubscriptionCommandValidator()
    {
        RuleFor(x => x.OrganisationId).NotEmpty();
    }
}
