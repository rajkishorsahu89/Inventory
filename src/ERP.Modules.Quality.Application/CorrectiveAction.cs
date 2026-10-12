using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Quality.Application;

public class CorrectiveAction : Entity
{
    public Guid InspectionId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTime? DueDate { get; private set; }
    public string Status { get; private set; } = "Open"; // Open / InProgress / Closed
    public DateTime CreatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public string? ClosingNotes { get; private set; }

    private CorrectiveAction() { }

    public static CorrectiveAction Create(Guid tenantId, Guid inspectionId, string title, string? description, string? assignedTo, DateTime? dueDate)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, InspectionId = inspectionId,
            Title = title.Trim(), Description = description?.Trim(), AssignedTo = assignedTo?.Trim(),
            DueDate = dueDate, CreatedAt = DateTime.UtcNow,
        };

    public void Update(string title, string? description, string? assignedTo, DateTime? dueDate, string status)
    {
        Title = title.Trim(); Description = description?.Trim(); AssignedTo = assignedTo?.Trim();
        DueDate = dueDate; Status = status;
    }

    public void Close(string? closingNotes)
    {
        Status = "Closed"; ClosedAt = DateTime.UtcNow; ClosingNotes = closingNotes?.Trim();
    }
}
