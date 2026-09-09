using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Subscriptions;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ExtendTrial;

public class ExtendTrialCommandHandler : IRequestHandler<ExtendTrialCommand>
{
    private readonly SubscriptionService _subscriptionService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public ExtendTrialCommandHandler(
        SubscriptionService subscriptionService,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _subscriptionService = subscriptionService;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(ExtendTrialCommand request, CancellationToken cancellationToken)
    {
        await _subscriptionService.ExtendTrial(request.OrganisationId, request.AdditionalDays, cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Subscription.ExtendTrial",
            request.OrganisationId,
            $"Extended trial by {request.AdditionalDays} day(s).",
            cancellationToken);
    }
}
