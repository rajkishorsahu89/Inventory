namespace ERP.Modules.Quality.Application;

public record QualityLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, string Result, string? Notes);
public record QualityInspectionDto(Guid Id, string ReferenceType, Guid? ReferenceId, string InspectorName,
    string Status, DateTime CreatedAt, DateTime? InspectedAt, string? Notes, IReadOnlyList<QualityLineDto> Lines);

public record CreateQualityLineRequest(Guid ProductId, string ProductName, int Qty);
public record CreateInspectionRequest(string ReferenceType, Guid? ReferenceId, string InspectorName, string? Notes, List<CreateQualityLineRequest> Lines);

public record LineResultRequest(Guid LineId, string Result, string? Notes);
public record CloseInspectionRequest(string OverallResult, List<LineResultRequest> LineResults);

public interface IQualityService
{
    Task<IReadOnlyList<QualityInspectionDto>> GetInspections(CancellationToken ct);
    Task<QualityInspectionDto?> GetInspection(Guid id, CancellationToken ct);
    Task<Guid> CreateInspection(Guid tenantId, CreateInspectionRequest request, CancellationToken ct);
    Task CloseInspection(Guid id, CloseInspectionRequest request, CancellationToken ct);
}
