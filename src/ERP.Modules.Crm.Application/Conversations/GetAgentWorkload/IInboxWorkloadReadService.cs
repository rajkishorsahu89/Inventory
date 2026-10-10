namespace ERP.Modules.Crm.Application.Conversations.GetAgentWorkload;

public interface IInboxWorkloadReadService
{
    Task<IReadOnlyList<AgentWorkloadDto>> GetAsync(CancellationToken ct);
}
