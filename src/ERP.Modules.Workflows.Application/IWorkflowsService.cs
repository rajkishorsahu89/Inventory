namespace ERP.Modules.Workflows.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record WorkflowStepDto(
    Guid Id, int StepOrder, string StepName,
    string ApproverType, string ApproverId, int DaysToRespond,
    bool IsParallel = false, string? EscalateTo = null,
    string? StepCondition = null, decimal? StepConditionValue = null);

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
    IReadOnlyList<WorkflowDecisionDto> Decisions,
    Guid? SubmittedByUserId = null,
    DateTime? StepDeadline = null,
    string? EntityRef = null);

// ── Requests ──────────────────────────────────────────────────────────────────

public record WorkflowStepRequest(
    int StepOrder, string StepName,
    string ApproverType, string ApproverId, int DaysToRespond,
    bool IsParallel = false, string? EscalateTo = null,
    string? StepCondition = null, decimal? StepConditionValue = null);

public record WorkflowDelegationDto(
    Guid Id, string DelegatorEmail, string DelegateEmail,
    DateTime FromDate, DateTime ToDate, bool IsActive, string? Reason, DateTime CreatedAt);

public record CreateDelegationRequest(
    string DelegatorEmail, string DelegateEmail,
    DateTime FromDate, DateTime ToDate, string? Reason);

public record CreateWorkflowDefinitionRequest(
    string Name, string EntityType,
    string TriggerCondition, decimal? TriggerValue,
    List<WorkflowStepRequest> Steps);

public record UpdateWorkflowDefinitionRequest(
    string Name, string EntityType,
    string TriggerCondition, decimal? TriggerValue,
    List<WorkflowStepRequest> Steps);

public record DecideRequest(string Decision, string? Notes);

public record EntityTypeBreakdownDto(string EntityType, int Total, int Pending, int Approved, int Rejected);
public record DefinitionStatsDto(Guid Id, string Name, string EntityType, bool IsActive, int TotalRuns, int Pending, int Approved, int Rejected, double ApprovalRate);
public record WorkflowDashboardDto(
    int TotalDefinitions, int ActiveDefinitions,
    int TotalInstances, int PendingInstances, int ApprovedInstances, int RejectedInstances,
    IReadOnlyList<EntityTypeBreakdownDto> ByEntityType,
    IReadOnlyList<DefinitionStatsDto> DefinitionStats,
    IReadOnlyList<WorkflowInstanceDto> RecentActivity);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IWorkflowsService
{
    Task<IReadOnlyList<WorkflowDefinitionSummaryDto>> GetDefinitions(CancellationToken ct);
    Task<WorkflowDefinitionDto?> GetDefinition(Guid id, CancellationToken ct);
    Task<Guid> CreateDefinition(Guid tenantId, CreateWorkflowDefinitionRequest request, CancellationToken ct);
    Task UpdateDefinition(Guid id, UpdateWorkflowDefinitionRequest request, CancellationToken ct);
    Task ToggleDefinition(Guid id, CancellationToken ct);
    Task DeleteDefinition(Guid id, CancellationToken ct);

    Task<IReadOnlyList<WorkflowInstanceDto>> GetPendingInstances(string userEmail, string? userRole, CancellationToken ct);
    Task<WorkflowInstanceDto?> GetInstance(Guid id, CancellationToken ct);
    Task<WorkflowInstanceDto?> GetInstanceByEntity(string entityType, Guid entityId, CancellationToken ct);
    Task<Guid?> StartWorkflow(Guid tenantId, string entityType, Guid entityId, decimal? amount, Guid? submittedByUserId, string? entityRef, CancellationToken ct);
    Task Decide(Guid instanceId, string actorEmail, DecideRequest request, CancellationToken ct);
    Task<IReadOnlyList<string>> GetPendingEntityIds(string entityType, Guid tenantId, CancellationToken ct);
    Task<IReadOnlyList<WorkflowInstanceDto>> GetInstancesForDefinition(Guid definitionId, CancellationToken ct);
    Task<WorkflowDashboardDto> GetDashboard(CancellationToken ct);

    // Delegation
    Task<IReadOnlyList<WorkflowDelegationDto>> GetDelegations(Guid tenantId, CancellationToken ct);
    Task<Guid> CreateDelegation(Guid tenantId, CreateDelegationRequest request, CancellationToken ct);
    Task DeleteDelegation(Guid id, CancellationToken ct);
    Task<IReadOnlyList<string>> GetActiveDelegators(Guid tenantId, string delegateEmail, CancellationToken ct);

    // Escalation
    Task<IReadOnlyList<WorkflowInstanceDto>> GetOverdueInstances(CancellationToken ct);
}
