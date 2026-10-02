using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ReactivateSubscription;

public record ReactivateSubscriptionCommand(Guid OrganisationId) : IRequest;
