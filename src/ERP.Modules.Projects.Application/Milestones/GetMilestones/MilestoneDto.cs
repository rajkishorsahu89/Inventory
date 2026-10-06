namespace ERP.Modules.Projects.Application.Milestones.GetMilestones;

public record MilestoneDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    DateOnly DueDate,
    DateTime? CompletedAt,
    DateTime CreatedAt);
