using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ActivateSubscription;

public class ActivateSubscriptionCommandHandler : IRequestHandler<ActivateSubscriptionCommand>
{
    private readonly SubscriptionService _subscriptionService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public ActivateSubscriptionCommandHandler(
        SubscriptionService subscriptionService,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _subscriptionService = subscriptionService;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(ActivateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        await _subscriptionService.Activate(request.OrganisationId, cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Subscription.Activate",
            request.OrganisationId,
            "Activated the subscription (converted to paid).",
            cancellationToken);
    }
}
