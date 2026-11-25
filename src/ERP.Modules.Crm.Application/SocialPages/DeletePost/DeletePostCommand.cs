using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.DeletePost;

public record DeletePostCommand(Guid ConnectionId, string PostId) : IRequest;
