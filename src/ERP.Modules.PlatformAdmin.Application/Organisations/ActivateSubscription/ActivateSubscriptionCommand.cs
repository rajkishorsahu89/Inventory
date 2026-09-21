using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ActivateSubscription;

public record ActivateSubscriptionCommand(Guid OrganisationId) : IRequest;
