namespace ERP.Modules.Workflows.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record WorkflowStepDto(
    Guid Id, int StepOrder, string StepName,
    string ApproverType, string ApproverId, int DaysToRespond);

public record WorkflowDefinitionDto(
    Guid Id, string Name, string EntityType,
    string TriggerCondition, decimal? TriggerValue,
    bool IsActive, DateTime CreatedAt,
    IReadOnlyList<WorkflowStepDto> Steps);

public record WorkflowDefinitionSummaryDto(
    Guid Id, string Name, string EntityType,
    string TriggerCondition, decimal? TriggerValue,
    bool IsActive, int StepCount, DateTime CreatedAt);

public record WorkflowDecisionDto(
    Guid Id, int StepOrder, string Decision,
    string ActorId, string? Notes, DateTime DecidedAt);

public record WorkflowInstanceDto(
    Guid Id, Guid DefinitionId, string DefinitionName,
    string EntityType, Guid EntityId, string Status,
    int CurrentStepOrder, DateTime CreatedAt,
    IReadOnlyList<WorkflowDecisionDto> Decisions);

// ── Requests ──────────────────────────────────────────────────────────────────

public record WorkflowStepRequest(
    int StepOrder, string StepName,
    string ApproverType, string ApproverId, int DaysToRespond);

public record CreateWorkflowDefinitionRequest(
    string Name, string EntityType,
    string TriggerCondition, decimal? TriggerValue,
    List<WorkflowStepRequest> Steps);

public record UpdateWorkflowDefinitionRequest(
    string Name, string EntityType,
    string TriggerCondition, decimal? TriggerValue,
    List<WorkflowStepRequest> Steps);

public record DecideRequest(string Decision, string? Notes);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IWorkflowsService
{
    Task<IReadOnlyList<WorkflowDefinitionSummaryDto>> GetDefinitions(CancellationToken ct);
    Task<WorkflowDefinitionDto?> GetDefinition(Guid id, CancellationToken ct);
    Task<Guid> CreateDefinition(Guid tenantId, CreateWorkflowDefinitionRequest request, CancellationToken ct);
    Task UpdateDefinition(Guid id, UpdateWorkflowDefinitionRequest request, CancellationToken ct);
    Task ToggleDefinition(Guid id, CancellationToken ct);
    Task DeleteDefinition(Guid id, CancellationToken ct);

    Task<IReadOnlyList<WorkflowInstanceDto>> GetPendingInstances(string approverId, CancellationToken ct);
    Task<WorkflowInstanceDto?> GetInstance(Guid id, CancellationToken ct);
    Task<Guid?> StartWorkflow(Guid tenantId, string entityType, Guid entityId, decimal? amount, CancellationToken ct);
    Task Decide(Guid instanceId, string actorId, DecideRequest request, CancellationToken ct);
}
