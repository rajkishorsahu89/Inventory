using ERP.Modules.Workflows.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Workflows.Infrastructure.Persistence;

public class WorkflowsService : IWorkflowsService
{
    private readonly WorkflowsDbContext _db;

    public WorkflowsService(WorkflowsDbContext db) => _db = db;

    public async Task<IReadOnlyList<WorkflowDefinitionSummaryDto>> GetDefinitions(CancellationToken ct)
    {
        var rows = await _db.Definitions.AsNoTracking().Include(d => d.Steps)
            .OrderByDescending(d => d.CreatedAt).ToListAsync(ct);
        return rows.Select(d => new WorkflowDefinitionSummaryDto(
            d.Id, d.Name, d.EntityType, d.TriggerCondition, d.TriggerValue,
            d.IsActive, d.Steps.Count, d.CreatedAt)).ToList();
    }

    public async Task<WorkflowDefinitionDto?> GetDefinition(Guid id, CancellationToken ct)
    {
        var d = await _db.Definitions.AsNoTracking().Include(x => x.Steps)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        return d is null ? null : ToDto(d);
    }

    public async Task<Guid> CreateDefinition(Guid tenantId, CreateWorkflowDefinitionRequest request, CancellationToken ct)
    {
        var def = new WorkflowDefinition
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            EntityType = request.EntityType,
            TriggerCondition = request.TriggerCondition,
            TriggerValue = request.TriggerValue,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        def.Steps = request.Steps.Select(s => MapStep(s, tenantId, def.Id)).ToList();
        _db.Definitions.Add(def);
        await _db.SaveChangesAsync(ct);
        return def.Id;
    }

    public async Task UpdateDefinition(Guid id, UpdateWorkflowDefinitionRequest request, CancellationToken ct)
    {
        var def = await _db.Definitions.SingleOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new InvalidOperationException("Definition not found.");
        def.Name = request.Name;
        def.EntityType = request.EntityType;
        def.TriggerCondition = request.TriggerCondition;
        def.TriggerValue = request.TriggerValue;

        await _db.Steps.Where(s => s.DefinitionId == id).ExecuteDeleteAsync(ct);

        var newSteps = request.Steps.Select(s => MapStep(s, def.TenantId, def.Id)).ToList();
        if (newSteps.Count > 0)
            _db.Steps.AddRange(newSteps);

        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleDefinition(Guid id, CancellationToken ct)
    {
        var def = await _db.Definitions.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Definition not found.");
        def.IsActive = !def.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteDefinition(Guid id, CancellationToken ct)
    {
        var def = await _db.Definitions.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Definition not found.");
        _db.Definitions.Remove(def);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<WorkflowInstanceDto>> GetPendingInstances(string userEmail, string? userRole, CancellationToken ct)
    {
        var instances = await _db.Instances.AsNoTracking()
            .Include(i => i.Decisions)
            .Where(i => i.Status == "Pending")
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);

        var defIds = instances.Select(i => i.DefinitionId).Distinct().ToList();
        var defNames = await _db.Definitions.AsNoTracking()
            .Where(d => defIds.Contains(d.Id))
            .Select(d => new { d.Id, d.Name })
            .ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        var allSteps = await _db.Steps.AsNoTracking()
            .Where(s => defIds.Contains(s.DefinitionId))
            .ToListAsync(ct);
        var stepsByDef = allSteps.ToLookup(s => s.DefinitionId);

        var emailLower = userEmail.ToLowerInvariant();
        var roleLower = (userRole ?? "").ToLowerInvariant();

        // Find emails of people who delegated to me
        var now = DateTime.UtcNow;
        var activeDelegators = await _db.Delegations.AsNoTracking()
            .Where(d => d.IsActive && d.DelegateEmail.ToLower() == emailLower
                && d.FromDate <= now && d.ToDate >= now)
            .Select(d => d.DelegatorEmail.ToLower())
            .ToListAsync(ct);

        var result = new List<WorkflowInstanceDto>();
        foreach (var i in instances)
        {
            var currentStep = stepsByDef[i.DefinitionId]
                .FirstOrDefault(s => s.StepOrder == i.CurrentStepOrder);
            if (currentStep is null) continue;

            bool isApprover;
            if (currentStep.ApproverType == "Role")
            {
                isApprover = currentStep.ApproverId.ToLowerInvariant() == roleLower;
            }
            else
            {
                var approverList = currentStep.ApproverId.ToLowerInvariant()
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                // Direct match or delegate for one of the approvers
                isApprover = approverList.Contains(emailLower)
                    || (activeDelegators.Count > 0 && approverList.Any(a => activeDelegators.Contains(a)));
            }

            if (!isApprover) continue;

            // For parallel steps, skip if user has already voted
            if (currentStep.IsParallel && i.Decisions.Any(d =>
                d.StepOrder == i.CurrentStepOrder &&
                d.ActorId.Equals(emailLower, StringComparison.OrdinalIgnoreCase)))
                continue;

            DateTime? deadline = null;
            if (i.StepStartedAt.HasValue && currentStep.DaysToRespond > 0)
                deadline = i.StepStartedAt.Value.AddDays(currentStep.DaysToRespond);

            result.Add(ToInstanceDto(i, defNames.GetValueOrDefault(i.DefinitionId, ""), deadline));
        }
        return result;
    }

    public async Task<WorkflowInstanceDto?> GetInstance(Guid id, CancellationToken ct)
    {
        var i = await _db.Instances.AsNoTracking().Include(x => x.Decisions)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return null;
        var defName = await _db.Definitions.AsNoTracking()
            .Where(d => d.Id == i.DefinitionId).Select(d => d.Name).FirstOrDefaultAsync(ct) ?? "";
        return ToInstanceDto(i, defName, null);
    }

    public async Task<Guid?> StartWorkflow(Guid tenantId, string entityType, Guid entityId, decimal? amount, Guid? submittedByUserId, string? entityRef, CancellationToken ct)
    {
        var defs = await _db.Definitions.AsNoTracking().Include(d => d.Steps)
            .Where(d => d.IsActive && d.EntityType == entityType && d.TenantId == tenantId)
            .ToListAsync(ct);

        var matching = defs.FirstOrDefault(d =>
            d.TriggerCondition == "Always" ||
            (d.TriggerCondition == "AmountGt" && amount > d.TriggerValue) ||
            (d.TriggerCondition == "AmountGte" && amount >= d.TriggerValue));

        if (matching is null) return null;

        var alreadyPending = await _db.Instances.AnyAsync(
            i => i.EntityId == entityId && i.TenantId == tenantId && i.Status == "Pending", ct);
        if (alreadyPending) return null;

        // Find the first step that meets its condition
        var orderedSteps = matching.Steps.OrderBy(s => s.StepOrder).ToList();
        var firstStep = orderedSteps.FirstOrDefault(s => StepConditionMet(s, amount));
        if (firstStep is null) return null;

        var instance = new WorkflowInstance
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            DefinitionId = matching.Id,
            EntityType = entityType,
            EntityId = entityId,
            Status = "Pending",
            CurrentStepOrder = firstStep.StepOrder,
            CreatedAt = DateTime.UtcNow,
            SubmittedByUserId = submittedByUserId,
            StepStartedAt = DateTime.UtcNow,
            EntityRef = entityRef,
            TriggerAmount = amount,
        };
        _db.Instances.Add(instance);
        await _db.SaveChangesAsync(ct);
        return instance.Id;
    }

    public async Task Decide(Guid instanceId, string actorEmail, DecideRequest request, CancellationToken ct)
    {
        var instance = await _db.Instances.Include(i => i.Decisions)
            .SingleOrDefaultAsync(i => i.Id == instanceId, ct)
            ?? throw new InvalidOperationException("Instance not found.");

        var decision = new WorkflowDecision
        {
            Id = Guid.NewGuid(),
            TenantId = instance.TenantId,
            InstanceId = instanceId,
            StepOrder = instance.CurrentStepOrder,
            Decision = request.Decision,
            ActorId = actorEmail,
            Notes = request.Notes,
            DecidedAt = DateTime.UtcNow,
        };
        instance.Decisions.Add(decision);

        if (request.Decision == "Rejected")
        {
            instance.Status = "Rejected";
        }
        else
        {
            var steps = await _db.Steps.AsNoTracking()
                .Where(s => s.DefinitionId == instance.DefinitionId)
                .OrderBy(s => s.StepOrder)
                .ToListAsync(ct);

            var currentStep = steps.FirstOrDefault(s => s.StepOrder == instance.CurrentStepOrder);
            bool shouldAdvance = true;

            // Parallel approval: all User approvers must vote Approved before advancing
            if (currentStep?.IsParallel == true && currentStep.ApproverType == "User")
            {
                var required = currentStep.ApproverId
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var approvedSet = instance.Decisions
                    .Where(d => d.StepOrder == instance.CurrentStepOrder && d.Decision == "Approved")
                    .Select(d => d.ActorId.ToLowerInvariant())
                    .ToHashSet();
                shouldAdvance = required.All(a => approvedSet.Contains(a.ToLowerInvariant()));
            }

            if (shouldAdvance)
            {
                // Find next step, skipping those whose condition is not met (conditional branching)
                var nextStep = steps.FirstOrDefault(s =>
                    s.StepOrder > instance.CurrentStepOrder
                    && StepConditionMet(s, instance.TriggerAmount));

                if (nextStep is null)
                    instance.Status = "Approved";
                else
                {
                    instance.CurrentStepOrder = nextStep.StepOrder;
                    instance.StepStartedAt = DateTime.UtcNow;
                }
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<WorkflowInstanceDto?> GetInstanceByEntity(string entityType, Guid entityId, CancellationToken ct)
    {
        var i = await _db.Instances.AsNoTracking().Include(x => x.Decisions)
            .Where(x => x.EntityType == entityType && x.EntityId == entityId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (i is null) return null;
        var defName = await _db.Definitions.AsNoTracking()
            .Where(d => d.Id == i.DefinitionId).Select(d => d.Name).FirstOrDefaultAsync(ct) ?? "";
        return ToInstanceDto(i, defName, null);
    }

    public async Task<IReadOnlyList<string>> GetPendingEntityIds(string entityType, Guid tenantId, CancellationToken ct)
    {
        return await _db.Instances.AsNoTracking()
            .Where(i => i.EntityType == entityType && i.TenantId == tenantId && i.Status == "Pending")
            .Select(i => i.EntityId.ToString())
            .ToListAsync(ct);
    }

    public async Task<WorkflowDashboardDto> GetDashboard(CancellationToken ct)
    {
        var definitions = await _db.Definitions.AsNoTracking().ToListAsync(ct);
        var instances   = await _db.Instances.AsNoTracking().ToListAsync(ct);

        var defMap = definitions.ToDictionary(d => d.Id);

        var byEntityType = instances
            .GroupBy(i => i.EntityType)
            .Select(g => new EntityTypeBreakdownDto(
                g.Key, g.Count(),
                g.Count(i => i.Status == "Pending"),
                g.Count(i => i.Status == "Approved"),
                g.Count(i => i.Status == "Rejected")))
            .OrderByDescending(x => x.Total)
            .ToList();

        var defStats = definitions.Select(def =>
            {
                var group    = instances.Where(i => i.DefinitionId == def.Id).ToList();
                var total    = group.Count;
                var approved = group.Count(i => i.Status == "Approved");
                return new DefinitionStatsDto(
                    def.Id, def.Name, def.EntityType, def.IsActive,
                    total,
                    group.Count(i => i.Status == "Pending"),
                    approved,
                    group.Count(i => i.Status == "Rejected"),
                    total > 0 ? Math.Round((double)approved / total * 100, 1) : 0);
            })
            .OrderByDescending(x => x.TotalRuns)
            .ThenBy(x => x.Name)
            .ToList();

        var recent = instances
            .OrderByDescending(i => i.CreatedAt).Take(15)
            .Select(i => ToInstanceDto(i, defMap.GetValueOrDefault(i.DefinitionId)?.Name ?? "", null))
            .ToList();

        return new WorkflowDashboardDto(
            definitions.Count,
            definitions.Count(d => d.IsActive),
            instances.Count,
            instances.Count(i => i.Status == "Pending"),
            instances.Count(i => i.Status == "Approved"),
            instances.Count(i => i.Status == "Rejected"),
            byEntityType, defStats, recent);
    }

    public async Task<IReadOnlyList<WorkflowInstanceDto>> GetInstancesForDefinition(Guid definitionId, CancellationToken ct)
    {
        var rows = await _db.Instances.AsNoTracking().Include(x => x.Decisions)
            .Where(x => x.DefinitionId == definitionId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .ToListAsync(ct);
        var defName = await _db.Definitions.AsNoTracking()
            .Where(d => d.Id == definitionId).Select(d => d.Name).FirstOrDefaultAsync(ct) ?? "";
        return rows.Select(i => ToInstanceDto(i, defName, null)).ToList();
    }

    // ── Delegation ────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<WorkflowDelegationDto>> GetDelegations(Guid tenantId, CancellationToken ct)
    {
        return await _db.Delegations.AsNoTracking()
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new WorkflowDelegationDto(
                d.Id, d.DelegatorEmail, d.DelegateEmail,
                d.FromDate, d.ToDate, d.IsActive, d.Reason, d.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<Guid> CreateDelegation(Guid tenantId, CreateDelegationRequest request, CancellationToken ct)
    {
        var d = new WorkflowDelegation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            DelegatorEmail = request.DelegatorEmail,
            DelegateEmail = request.DelegateEmail,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            IsActive = true,
            Reason = request.Reason,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Delegations.Add(d);
        await _db.SaveChangesAsync(ct);
        return d.Id;
    }

    public async Task DeleteDelegation(Guid id, CancellationToken ct)
    {
        var d = await _db.Delegations.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Delegation not found.");
        _db.Delegations.Remove(d);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetActiveDelegators(Guid tenantId, string delegateEmail, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var emailLower = delegateEmail.ToLowerInvariant();
        return await _db.Delegations.AsNoTracking()
            .Where(d => d.IsActive
                && d.DelegateEmail.ToLower() == emailLower
                && d.FromDate <= now && d.ToDate >= now)
            .Select(d => d.DelegatorEmail)
            .ToListAsync(ct);
    }

    // ── Escalation ────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<WorkflowInstanceDto>> GetOverdueInstances(CancellationToken ct)
    {
        var instances = await _db.Instances.AsNoTracking()
            .Include(i => i.Decisions)
            .Where(i => i.Status == "Pending" && i.StepStartedAt != null)
            .ToListAsync(ct);

        var defIds = instances.Select(i => i.DefinitionId).Distinct().ToList();
        var allSteps = await _db.Steps.AsNoTracking()
            .Where(s => defIds.Contains(s.DefinitionId))
            .ToListAsync(ct);
        var defNames = await _db.Definitions.AsNoTracking()
            .Where(d => defIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        var now = DateTime.UtcNow;
        var overdue = instances.Where(i =>
        {
            var step = allSteps.FirstOrDefault(s =>
                s.DefinitionId == i.DefinitionId && s.StepOrder == i.CurrentStepOrder);
            if (step is null || step.DaysToRespond <= 0) return false;
            return i.StepStartedAt!.Value.AddDays(step.DaysToRespond) < now;
        }).ToList();

        return overdue.Select(i =>
        {
            var step = allSteps.FirstOrDefault(s =>
                s.DefinitionId == i.DefinitionId && s.StepOrder == i.CurrentStepOrder);
            DateTime? deadline = step is not null && i.StepStartedAt.HasValue
                ? i.StepStartedAt.Value.AddDays(step.DaysToRespond)
                : null;
            return ToInstanceDto(i, defNames.GetValueOrDefault(i.DefinitionId, ""), deadline);
        }).ToList();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static bool StepConditionMet(WorkflowStep step, decimal? amount) =>
        step.StepCondition switch
        {
            null or "" or "Always" => true,
            "AmountGt"  => amount > step.StepConditionValue,
            "AmountGte" => amount >= step.StepConditionValue,
            "AmountLt"  => amount < step.StepConditionValue,
            "AmountLte" => amount <= step.StepConditionValue,
            _ => true,
        };

    private static WorkflowStep MapStep(WorkflowStepRequest s, Guid tenantId, Guid definitionId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DefinitionId = definitionId,
        StepOrder = s.StepOrder,
        StepName = s.StepName,
        ApproverType = s.ApproverType,
        ApproverId = s.ApproverId,
        DaysToRespond = s.DaysToRespond,
        IsParallel = s.IsParallel,
        EscalateTo = s.EscalateTo,
        StepCondition = s.StepCondition,
        StepConditionValue = s.StepConditionValue,
    };

    private static WorkflowDefinitionDto ToDto(WorkflowDefinition d) => new(
        d.Id, d.Name, d.EntityType, d.TriggerCondition, d.TriggerValue, d.IsActive, d.CreatedAt,
        d.Steps.OrderBy(s => s.StepOrder).Select(s => new WorkflowStepDto(
            s.Id, s.StepOrder, s.StepName, s.ApproverType, s.ApproverId, s.DaysToRespond,
            s.IsParallel, s.EscalateTo, s.StepCondition, s.StepConditionValue)).ToList());

    private static WorkflowInstanceDto ToInstanceDto(WorkflowInstance i, string defName, DateTime? stepDeadline) => new(
        i.Id, i.DefinitionId, defName, i.EntityType, i.EntityId, i.Status, i.CurrentStepOrder, i.CreatedAt,
        i.Decisions.OrderBy(d => d.DecidedAt).Select(d => new WorkflowDecisionDto(
            d.Id, d.StepOrder, d.Decision, d.ActorId, d.Notes, d.DecidedAt)).ToList(),
        i.SubmittedByUserId,
        stepDeadline,
        i.EntityRef);
}
