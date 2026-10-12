namespace ERP.Modules.Quality.Application;

public record QualityLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, string Result, string? Notes);
public record QualityInspectionDto(Guid Id, string ReferenceType, Guid? ReferenceId, string InspectorName,
    string Status, DateTime CreatedAt, DateTime? InspectedAt, string? Notes, IReadOnlyList<QualityLineDto> Lines);

public record CreateQualityLineRequest(Guid ProductId, string ProductName, int Qty);
public record CreateInspectionRequest(string ReferenceType, Guid? ReferenceId, string InspectorName, string? Notes, List<CreateQualityLineRequest> Lines);

public record LineResultRequest(Guid LineId, string Result, string? Notes);
public record CloseInspectionRequest(string OverallResult, List<LineResultRequest> LineResults);

public record CorrectiveActionDto(Guid Id, Guid InspectionId, string Title, string? Description, string? AssignedTo, DateTime? DueDate, string Status, DateTime CreatedAt, DateTime? ClosedAt, string? ClosingNotes);
public record CreateCorrectiveActionRequest(Guid InspectionId, string Title, string? Description, string? AssignedTo, DateTime? DueDate);
public record UpdateCorrectiveActionRequest(string Title, string? Description, string? AssignedTo, DateTime? DueDate, string Status);
public record CloseCorrectiveActionRequest(string? ClosingNotes);

public interface IQualityService
{
    Task<IReadOnlyList<QualityInspectionDto>> GetInspections(CancellationToken ct);
    Task<QualityInspectionDto?> GetInspection(Guid id, CancellationToken ct);
    Task<Guid> CreateInspection(Guid tenantId, CreateInspectionRequest request, CancellationToken ct);
    Task CloseInspection(Guid id, CloseInspectionRequest request, CancellationToken ct);

    // Corrective Actions
    Task<IReadOnlyList<CorrectiveActionDto>> GetCorrectiveActions(CancellationToken ct);
    Task<Guid> CreateCorrectiveAction(Guid tenantId, CreateCorrectiveActionRequest request, CancellationToken ct);
    Task UpdateCorrectiveAction(Guid id, UpdateCorrectiveActionRequest request, CancellationToken ct);
    Task CloseCorrectiveAction(Guid id, CloseCorrectiveActionRequest request, CancellationToken ct);
    Task DeleteCorrectiveAction(Guid id, CancellationToken ct);
}
