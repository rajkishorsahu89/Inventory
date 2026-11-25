using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.DisconnectPage;

public record DisconnectPageCommand(Guid ConnectionId) : IRequest;
