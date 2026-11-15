namespace ERP.Modules.Crm.Application.Automation;

public record AutomationTriggerDto(string Type, string? Keyword, int? NoReplyHours, string? ButtonPayload = null);
public record AutomationStepDto(
    Guid Id, int Order, string ActionType,
    string? TemplateId, string? TemplateName, string? MessageBody,
    int? WaitMinutes, string? AgentId, string? AgentName,
    string? StageId, string? StageName, string? LabelId, string? LabelName, string? TaskTitle,
    string? ListButtonText = null, string? ListSectionsJson = null);

public record AutomationFlowDto(
    Guid Id, string Channel, string Name, string? Description, string Status,
    AutomationTriggerDto Trigger, IReadOnlyList<AutomationStepDto> Steps,
    bool StopOnReply, int TotalRuns, DateTime? LastTriggeredAt, DateTime CreatedAt, DateTime UpdatedAt);

public record CreateAutomationFlowRequest(
    string Channel, string Name, string? Description,
    AutomationTriggerDto Trigger,
    IReadOnlyList<AutomationStepDto> Steps,
    bool StopOnReply);

public record UpdateAutomationFlowRequest(
    string Name, string? Description,
    AutomationTriggerDto Trigger,
    IReadOnlyList<AutomationStepDto> Steps,
    bool StopOnReply);

public record SetFlowStatusRequest(string Status);

public interface IAutomationFlowService
{
    Task<IReadOnlyList<AutomationFlowDto>> GetAll(string? channel, CancellationToken ct);
    Task<AutomationFlowDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, CreateAutomationFlowRequest request, CancellationToken ct);
    Task Update(Guid id, UpdateAutomationFlowRequest request, CancellationToken ct);
    Task SetStatus(Guid id, string status, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
}
