using ERP.Modules.Projects.Application.Health;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class ProjectHealthService : IProjectHealthService
{
    private readonly ProjectsDbContext _db;

    public ProjectHealthService(ProjectsDbContext db) => _db = db;

    public async Task<ProjectHealthDto?> GetHealth(Guid projectId, CancellationToken ct)
    {
        var project = await _db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == projectId, ct);
        if (project is null) return null;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var tasks = await _db.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId).ToListAsync(ct);
        var milestones = await _db.Milestones.AsNoTracking().Where(m => m.ProjectId == projectId).ToListAsync(ct);
        var expenses = await _db.Expenses.AsNoTracking().Where(e => e.ProjectId == projectId).ToListAsync(ct);
        var timeEntries = await _db.TimeEntries.AsNoTracking().Where(t => t.ProjectId == projectId).ToListAsync(ct);

        var totalTasks = tasks.Count;
        var completedTasks = tasks.Count(t => t.Status.ToString() == "Done");
        var inProgressTasks = tasks.Count(t => t.Status.ToString() == "InProgress");
        var overdueTasks = tasks.Count(t => t.DueDate.HasValue && t.DueDate < today && t.Status.ToString() != "Done");
        var completionPct = totalTasks > 0 ? Math.Round((decimal)completedTasks / totalTasks * 100, 1) : 0;

        var totalExpenses = expenses.Sum(e => e.Amount);
        decimal? budgetUsedPct = project.Budget is > 0 ? Math.Round(totalExpenses / project.Budget.Value * 100, 1) : null;

        var totalMilestones = milestones.Count;
        var completedMilestones = milestones.Count(m => m.CompletedAt.HasValue);
        var overdueMilestones = milestones.Count(m => !m.CompletedAt.HasValue && m.DueDate < today);
        var upcomingMilestones = milestones.Count(m => !m.CompletedAt.HasValue && m.DueDate >= today && m.DueDate <= today.AddDays(14));

        var totalHours = timeEntries.Sum(t => t.Hours);
        var billableHours = timeEntries.Where(t => t.IsBillable).Sum(t => t.Hours);

        var health = overdueTasks > 2 || overdueMilestones > 0 || budgetUsedPct > 90
            ? (overdueTasks > 5 || overdueMilestones > 2 || budgetUsedPct > 110 ? "OffTrack" : "AtRisk")
            : "OnTrack";

        return new ProjectHealthDto(
            projectId, project.Name, project.Status.ToString(),
            totalTasks, completedTasks, inProgressTasks, overdueTasks, completionPct,
            budgetUsedPct, totalExpenses > 0 ? totalExpenses : null, project.Budget,
            totalMilestones, completedMilestones, overdueMilestones, upcomingMilestones,
            billableHours, totalHours, health);
    }
}
