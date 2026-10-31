using ERP.Modules.Crm.Application.AiCalls;
using ERP.Modules.Crm.Domain.AiCalls;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class AiCallAgentService : IAiCallAgentService
{
    private readonly CrmDbContext _db;

    public AiCallAgentService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<AiCallAgentDto>> GetAll(CancellationToken ct)
    {
        var rows = await _db.AiCallAgents
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<AiCallAgentDto?> GetById(Guid id, CancellationToken ct)
    {
        var a = await _db.AiCallAgents.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return a is null ? null : ToDto(a);
    }

    public async Task<Guid> Create(Guid tenantId, CreateAiCallAgentRequest req, CancellationToken ct)
    {
        var agent = AiCallAgent.Create(
            tenantId, req.Name, req.Description, req.Direction, req.Goal,
            req.AgentVoice, req.AgentPersonaName, req.Greeting,
            req.MaxAttempts, req.RetryIntervalHours, req.CallWindowStart, req.CallWindowEnd);
        _db.AiCallAgents.Add(agent);
        await _db.SaveChangesAsync(ct);
        return agent.Id;
    }

    public async Task Update(Guid id, UpdateAiCallAgentRequest req, CancellationToken ct)
    {
        var agent = await _db.AiCallAgents.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Agent not found.");
        agent.Update(req.Name, req.Description, req.AgentPersonaName, req.AgentVoice,
            req.Goal, req.Greeting, req.MaxAttempts, req.RetryIntervalHours,
            req.CallWindowStart, req.CallWindowEnd);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetStatus(Guid id, string status, CancellationToken ct)
    {
        var agent = await _db.AiCallAgents.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Agent not found.");
        agent.SetStatus(status);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var agent = await _db.AiCallAgents.FindAsync([id], ct);
        if (agent is null) return;
        _db.AiCallAgents.Remove(agent);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AiCallLogDto>> GetLogs(Guid agentId, CancellationToken ct)
    {
        var rows = await _db.AiCallLogs
            .AsNoTracking()
            .Where(l => l.AgentId == agentId)
            .OrderByDescending(l => l.StartedAt)
            .ToListAsync(ct);
        return rows.Select(l => new AiCallLogDto(
            l.Id, l.AgentId, l.ContactName, l.ContactPhone, l.Direction,
            l.Status, l.Outcome, l.DurationSeconds, l.StartedAt,
            l.TranscriptSummary, l.RecordingUrl)).ToList();
    }

    private static AiCallAgentDto ToDto(AiCallAgent a) => new(
        a.Id, a.Name, a.Description, a.Status, a.Direction, a.Goal,
        a.AgentVoice, a.AgentPersonaName, a.Greeting, a.MaxAttempts, a.RetryIntervalHours,
        a.CallWindowStart, a.CallWindowEnd, a.TotalCalls, a.ConnectedCalls, a.AppointmentsBooked,
        a.CreatedAt, a.UpdatedAt);
}
