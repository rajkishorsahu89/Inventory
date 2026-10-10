using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetAgentWorkload;

public record GetAgentWorkloadQuery : IRequest<IReadOnlyList<AgentWorkloadDto>>;
