namespace ERP.Modules.Projects.Application.Health;

public record ProjectHealthDto(
    Guid ProjectId,
    string ProjectName,
    string Status,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    decimal TaskCompletionPercent,
    decimal? BudgetUsedPercent,
    decimal? TotalExpenses,
    decimal? Budget,
    int TotalMilestones,
    int CompletedMilestones,
    int OverdueMilestones,
    int UpcomingMilestones,
    decimal TotalBillableHours,
    decimal TotalLoggedHours,
    string HealthStatus);  // "OnTrack" | "AtRisk" | "OffTrack"

public interface IProjectHealthService
{
    Task<ProjectHealthDto?> GetHealth(Guid projectId, CancellationToken ct);
}
