using ERP.Modules.Projects.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectTimeService : IProjectTimeService
{
    private readonly ProjectsDbContext _db;

    public ProjectTimeService(ProjectsDbContext db) => _db = db;

    public async Task<IReadOnlyList<TimeEntryDto>> GetEntries(Guid projectId, CancellationToken ct)
    {
        var rows = await _db.TimeEntries.AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .OrderByDescending(t => t.EntryDate)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<TimeEntryDto>> GetAllEntries(CancellationToken ct)
    {
        var rows = await _db.TimeEntries.AsNoTracking()
            .OrderByDescending(t => t.EntryDate)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<Guid> LogTime(Guid tenantId, LogTimeRequest request, CancellationToken ct)
    {
        var entry = TimeEntry.Create(tenantId, request.ProjectId, request.ProjectName, request.EmployeeName,
            request.EntryDate, request.Hours, request.Description, request.IsBillable, request.BillingRate);
        _db.TimeEntries.Add(entry);
        await _db.SaveChangesAsync(ct);
        return entry.Id;
    }

    public async Task ApproveEntry(Guid id, CancellationToken ct)
    {
        var entry = await _db.TimeEntries.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Time entry not found.");
        entry.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteEntry(Guid id, CancellationToken ct)
    {
        var entry = await _db.TimeEntries.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Time entry not found.");
        _db.TimeEntries.Remove(entry);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ProjectBillingSummary?> GetBillingSummary(Guid projectId, CancellationToken ct)
    {
        var entries = await _db.TimeEntries.AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .ToListAsync(ct);

        if (!entries.Any()) return null;

        var first = entries.First();
        return new ProjectBillingSummary(
            projectId, first.ProjectName,
            entries.Sum(e => e.Hours),
            entries.Where(e => e.IsBillable).Sum(e => e.Hours),
            entries.Sum(e => e.BillableAmount),
            entries.Count);
    }

    private static TimeEntryDto ToDto(TimeEntry t)
        => new(t.Id, t.ProjectId, t.ProjectName, t.EmployeeName, t.EntryDate, t.Hours,
            t.Description, t.IsBillable, t.BillingRate, t.Status, t.BillableAmount, t.CreatedAt);
}
