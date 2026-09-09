using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;

public class GetOrganisationSubscriptionQueryHandler : IRequestHandler<GetOrganisationSubscriptionQuery, SubscriptionDto?>
{
    private readonly SubscriptionService _subscriptionService;

    public GetOrganisationSubscriptionQueryHandler(SubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    public async Task<SubscriptionDto?> Handle(GetOrganisationSubscriptionQuery request, CancellationToken cancellationToken)
    {
        var subscription = await _subscriptionService.GetSubscription(request.OrganisationId, cancellationToken);

        return subscription is null
            ? null
            : new SubscriptionDto(subscription.PlanCode, subscription.Status.ToString(), subscription.StartDate, subscription.TrialEndsAt, subscription.ConvertedAt);
    }
}
