using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.SuspendSubscription;

public class SuspendSubscriptionCommandHandler : IRequestHandler<SuspendSubscriptionCommand>
{
    private readonly SubscriptionService _subscriptionService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public SuspendSubscriptionCommandHandler(
        SubscriptionService subscriptionService,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _subscriptionService = subscriptionService;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(SuspendSubscriptionCommand request, CancellationToken cancellationToken)
    {
        await _subscriptionService.Suspend(request.OrganisationId, cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Subscription.Suspend",
            request.OrganisationId,
            "Suspended the subscription for non-payment (past due).",
            cancellationToken);
    }
}
