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
            Steps = request.Steps.Select(s => new WorkflowStep
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                StepOrder = s.StepOrder,
                StepName = s.StepName,
                ApproverType = s.ApproverType,
                ApproverId = s.ApproverId,
                DaysToRespond = s.DaysToRespond,
            }).ToList()
        };
        _db.Definitions.Add(def);
        await _db.SaveChangesAsync(ct);
        return def.Id;
    }

    public async Task UpdateDefinition(Guid id, UpdateWorkflowDefinitionRequest request, CancellationToken ct)
    {
        var def = await _db.Definitions.Include(d => d.Steps).SingleOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new InvalidOperationException("Definition not found.");
        def.Name = request.Name;
        def.EntityType = request.EntityType;
        def.TriggerCondition = request.TriggerCondition;
        def.TriggerValue = request.TriggerValue;
        _db.Steps.RemoveRange(def.Steps);
        def.Steps = request.Steps.Select(s => new WorkflowStep
        {
            Id = Guid.NewGuid(),
            TenantId = def.TenantId,
            DefinitionId = def.Id,
            StepOrder = s.StepOrder,
            StepName = s.StepName,
            ApproverType = s.ApproverType,
            ApproverId = s.ApproverId,
            DaysToRespond = s.DaysToRespond,
        }).ToList();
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

    public async Task<IReadOnlyList<WorkflowInstanceDto>> GetPendingInstances(string approverId, CancellationToken ct)
    {
        var instances = await _db.Instances.AsNoTracking()
            .Include(i => i.Decisions)
            .Where(i => i.Status == "Pending")
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);

        var defNames = await _db.Definitions.AsNoTracking()
            .Select(d => new { d.Id, d.Name })
            .ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        var filteredSteps = await _db.Steps.AsNoTracking()
            .Where(s => s.ApproverId == approverId)
            .ToListAsync(ct);

        var stepsByDef = filteredSteps.ToLookup(s => s.DefinitionId);

        return instances
            .Where(i => stepsByDef[i.DefinitionId].Any(s => s.StepOrder == i.CurrentStepOrder))
            .Select(i => ToInstanceDto(i, defNames.GetValueOrDefault(i.DefinitionId, "")))
            .ToList();
    }

    public async Task<WorkflowInstanceDto?> GetInstance(Guid id, CancellationToken ct)
    {
        var i = await _db.Instances.AsNoTracking().Include(x => x.Decisions)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return null;
        var defName = await _db.Definitions.AsNoTracking()
            .Where(d => d.Id == i.DefinitionId).Select(d => d.Name).FirstOrDefaultAsync(ct) ?? "";
        return ToInstanceDto(i, defName);
    }

    public async Task<Guid?> StartWorkflow(Guid tenantId, string entityType, Guid entityId, decimal? amount, CancellationToken ct)
    {
        var defs = await _db.Definitions.AsNoTracking().Include(d => d.Steps)
            .Where(d => d.IsActive && d.EntityType == entityType && d.TenantId == tenantId)
            .ToListAsync(ct);

        var matching = defs.FirstOrDefault(d =>
            d.TriggerCondition == "Always" ||
            (d.TriggerCondition == "AmountGt" && amount > d.TriggerValue) ||
            (d.TriggerCondition == "AmountGte" && amount >= d.TriggerValue));

        if (matching is null) return null;

        var firstStep = matching.Steps.OrderBy(s => s.StepOrder).FirstOrDefault();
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
        };
        _db.Instances.Add(instance);
        await _db.SaveChangesAsync(ct);
        return instance.Id;
    }

    public async Task Decide(Guid instanceId, string actorId, DecideRequest request, CancellationToken ct)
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
            ActorId = actorId,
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
            var nextStep = steps.FirstOrDefault(s => s.StepOrder > instance.CurrentStepOrder);
            if (nextStep is null)
                instance.Status = "Approved";
            else
                instance.CurrentStepOrder = nextStep.StepOrder;
        }
        await _db.SaveChangesAsync(ct);
    }

    private static WorkflowDefinitionDto ToDto(WorkflowDefinition d) => new(
        d.Id, d.Name, d.EntityType, d.TriggerCondition, d.TriggerValue, d.IsActive, d.CreatedAt,
        d.Steps.OrderBy(s => s.StepOrder).Select(s => new WorkflowStepDto(
            s.Id, s.StepOrder, s.StepName, s.ApproverType, s.ApproverId, s.DaysToRespond)).ToList());

    private static WorkflowInstanceDto ToInstanceDto(WorkflowInstance i, string defName) => new(
        i.Id, i.DefinitionId, defName, i.EntityType, i.EntityId, i.Status, i.CurrentStepOrder, i.CreatedAt,
        i.Decisions.OrderBy(d => d.DecidedAt).Select(d => new WorkflowDecisionDto(
            d.Id, d.StepOrder, d.Decision, d.ActorId, d.Notes, d.DecidedAt)).ToList());
}
