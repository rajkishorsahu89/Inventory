using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.SuspendSubscription;

public record SuspendSubscriptionCommand(Guid OrganisationId) : IRequest;
