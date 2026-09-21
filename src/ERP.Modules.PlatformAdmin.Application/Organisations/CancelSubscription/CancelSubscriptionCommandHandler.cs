using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.CancelSubscription;

public class CancelSubscriptionCommandHandler : IRequestHandler<CancelSubscriptionCommand>
{
    private readonly SubscriptionService _subscriptionService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public CancelSubscriptionCommandHandler(
        SubscriptionService subscriptionService,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _subscriptionService = subscriptionService;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(CancelSubscriptionCommand request, CancellationToken cancellationToken)
    {
        await _subscriptionService.Cancel(request.OrganisationId, cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Subscription.Cancel",
            request.OrganisationId,
            "Cancelled the subscription — all modules deactivated.",
            cancellationToken);
    }
}
