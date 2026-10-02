using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ReactivateSubscription;

public class ReactivateSubscriptionCommandHandler : IRequestHandler<ReactivateSubscriptionCommand>
{
    private readonly SubscriptionService _subscriptionService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public ReactivateSubscriptionCommandHandler(
        SubscriptionService subscriptionService,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _subscriptionService = subscriptionService;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(ReactivateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        await _subscriptionService.Reactivate(request.OrganisationId, cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Subscription.Reactivate",
            request.OrganisationId,
            "Reactivated a cancelled subscription (win-back).",
            cancellationToken);
    }
}
