using FluentValidation;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.SuspendSubscription;

public class SuspendSubscriptionCommandValidator : AbstractValidator<SuspendSubscriptionCommand>
{
    public SuspendSubscriptionCommandValidator()
    {
        RuleFor(x => x.OrganisationId).NotEmpty();
    }
}
