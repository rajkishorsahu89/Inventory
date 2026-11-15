using ERP.Modules.Crm.Application.Automation;
using ERP.Modules.Crm.Domain.Automation;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class AutomationFlowService : IAutomationFlowService
{
    private readonly CrmDbContext _db;

    public AutomationFlowService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<AutomationFlowDto>> GetAll(string? channel, CancellationToken ct)
    {
        var query = _db.AutomationFlows
            .AsNoTracking()
            .Include(f => f.Steps)
            .OrderByDescending(f => f.CreatedAt)
            .AsQueryable();

        if (!string.IsNullOrEmpty(channel))
            query = query.Where(f => f.Channel == channel);

        var rows = await query.ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<AutomationFlowDto?> GetById(Guid id, CancellationToken ct)
    {
        var flow = await _db.AutomationFlows
            .AsNoTracking()
            .Include(f => f.Steps)
            .SingleOrDefaultAsync(f => f.Id == id, ct);
        return flow is null ? null : ToDto(flow);
    }

    public async Task<Guid> Create(Guid tenantId, CreateAutomationFlowRequest req, CancellationToken ct)
    {
        var flow = AutomationFlow.Create(
            tenantId, req.Channel, req.Name, req.Description,
            req.Trigger.Type, req.Trigger.Keyword, req.Trigger.NoReplyHours, req.StopOnReply,
            req.Trigger.ButtonPayload);

        var steps = req.Steps.Select((s, i) => AutomationStep.Create(
            tenantId, flow.Id, i + 1, s.ActionType,
            s.TemplateId, s.TemplateName, s.MessageBody, s.WaitMinutes,
            s.AgentId, s.AgentName, s.StageId, s.StageName,
            s.LabelId, s.LabelName, s.TaskTitle, s.ListButtonText, s.ListSectionsJson)).ToList();

        flow.Update(flow.Name, flow.Description, flow.TriggerType, flow.TriggerKeyword,
            flow.TriggerNoReplyHours, flow.StopOnReply, steps, flow.TriggerButtonPayload);

        _db.AutomationFlows.Add(flow);
        await _db.SaveChangesAsync(ct);
        return flow.Id;
    }

    public async Task Update(Guid id, UpdateAutomationFlowRequest req, CancellationToken ct)
    {
        var flow = await _db.AutomationFlows.Include(f => f.Steps).SingleOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new InvalidOperationException("Flow not found.");

        var steps = req.Steps.Select((s, i) => AutomationStep.Create(
            flow.TenantId, flow.Id, i + 1, s.ActionType,
            s.TemplateId, s.TemplateName, s.MessageBody, s.WaitMinutes,
            s.AgentId, s.AgentName, s.StageId, s.StageName,
            s.LabelId, s.LabelName, s.TaskTitle, s.ListButtonText, s.ListSectionsJson)).ToList();

        // Remove old steps then add new ones through EF
        _db.AutomationSteps.RemoveRange(_db.AutomationSteps.Where(s => s.FlowId == id));
        flow.Update(req.Name, req.Description, req.Trigger.Type, req.Trigger.Keyword,
            req.Trigger.NoReplyHours, req.StopOnReply, steps, req.Trigger.ButtonPayload);
        _db.AutomationSteps.AddRange(steps);

        await _db.SaveChangesAsync(ct);
    }

    public async Task SetStatus(Guid id, string status, CancellationToken ct)
    {
        var flow = await _db.AutomationFlows.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Flow not found.");
        flow.SetStatus(status);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var flow = await _db.AutomationFlows.FindAsync([id], ct);
        if (flow is null) return;
        _db.AutomationFlows.Remove(flow);
        await _db.SaveChangesAsync(ct);
    }

    private static AutomationFlowDto ToDto(AutomationFlow f) => new(
        f.Id, f.Channel, f.Name, f.Description, f.Status,
        new AutomationTriggerDto(f.TriggerType, f.TriggerKeyword, f.TriggerNoReplyHours, f.TriggerButtonPayload),
        f.Steps.OrderBy(s => s.Order).Select(s => new AutomationStepDto(
            s.Id, s.Order, s.ActionType, s.TemplateId, s.TemplateName, s.MessageBody,
            s.WaitMinutes, s.AgentId, s.AgentName, s.StageId, s.StageName,
            s.LabelId, s.LabelName, s.TaskTitle, s.ListButtonText, s.ListSectionsJson)).ToList(),
        f.StopOnReply, f.TotalRuns, f.LastTriggeredAt, f.CreatedAt, f.UpdatedAt);
}
