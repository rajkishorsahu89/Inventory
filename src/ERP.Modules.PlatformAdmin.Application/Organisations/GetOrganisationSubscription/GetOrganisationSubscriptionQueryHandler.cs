using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;

public class GetOrganisationSubscriptionQueryHandler : IRequestHandler<GetOrganisationSubscriptionQuery, SubscriptionDto?>
{
    private readonly SubscriptionService _subscriptionService;
    private readonly IOrganisationAdminReadService _readService;

    public GetOrganisationSubscriptionQueryHandler(SubscriptionService subscriptionService, IOrganisationAdminReadService readService)
    {
        _subscriptionService = subscriptionService;
        _readService = readService;
    }

    public async Task<SubscriptionDto?> Handle(GetOrganisationSubscriptionQuery request, CancellationToken cancellationToken)
    {
        var subscription = await _subscriptionService.GetSubscription(request.OrganisationId, cancellationToken);
        if (subscription is null)
            return null;

        var orgName = await _readService.GetOrganisationName(request.OrganisationId, cancellationToken) ?? "Unknown";
        return new SubscriptionDto(orgName, subscription.PlanCode, subscription.Status.ToString(), subscription.StartDate, subscription.TrialEndsAt, subscription.ConvertedAt);
    }
}
