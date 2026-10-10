using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.GetAgentWorkload;

public class GetAgentWorkloadQueryHandler : IRequestHandler<GetAgentWorkloadQuery, IReadOnlyList<AgentWorkloadDto>>
{
    private readonly IInboxWorkloadReadService _readService;

    public GetAgentWorkloadQueryHandler(IInboxWorkloadReadService readService)
        => _readService = readService;

    public Task<IReadOnlyList<AgentWorkloadDto>> Handle(GetAgentWorkloadQuery request, CancellationToken ct)
        => _readService.GetAsync(ct);
}
