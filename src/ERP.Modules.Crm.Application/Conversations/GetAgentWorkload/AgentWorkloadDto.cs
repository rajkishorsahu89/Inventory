namespace ERP.Modules.Crm.Application.Conversations.GetAgentWorkload;

public record AgentWorkloadDto(string AgentId, string AgentName, int Open, int Pending);
