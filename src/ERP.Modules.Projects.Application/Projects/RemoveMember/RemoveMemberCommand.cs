using MediatR;

namespace ERP.Modules.Projects.Application.Projects.RemoveMember;

public record RemoveMemberCommand(Guid ProjectId, Guid UserId) : IRequest;
