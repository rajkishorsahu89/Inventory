using MediatR;

namespace ERP.Modules.Projects.Application.Projects.AddMember;

public record AddMemberCommand(Guid ProjectId, Guid UserId) : IRequest;
