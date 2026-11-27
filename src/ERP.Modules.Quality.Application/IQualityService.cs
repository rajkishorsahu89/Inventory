namespace ERP.Modules.Quality.Application;

// ── Existing DTOs ─────────────────────────────────────────────────────────────
public record QualityLineDto(Guid Id, Guid ProductId, string ProductName, int Qty, string Result, string? Notes);
public record QualityInspectionDto(Guid Id, string ReferenceType, Guid? ReferenceId, string InspectorName,
    string Status, DateTime CreatedAt, DateTime? InspectedAt, string? Notes, IReadOnlyList<QualityLineDto> Lines,
    Guid? AqlPlanId = null, int? LotSize = null, int? SampleSize = null, int? DefectsFound = null, string? AqlDecision = null);

public record CreateQualityLineRequest(Guid ProductId, string ProductName, int Qty);
public record CreateInspectionRequest(string ReferenceType, Guid? ReferenceId, string InspectorName, string? Notes,
    List<CreateQualityLineRequest> Lines,
    Guid? AqlPlanId = null, int? LotSize = null);

public record LineResultRequest(Guid LineId, string Result, string? Notes);
public record CloseInspectionRequest(string OverallResult, List<LineResultRequest> LineResults);

public record CorrectiveActionDto(Guid Id, Guid InspectionId, string Title, string? Description, string? AssignedTo, DateTime? DueDate, string Status, DateTime CreatedAt, DateTime? ClosedAt, string? ClosingNotes);
public record CreateCorrectiveActionRequest(Guid InspectionId, string Title, string? Description, string? AssignedTo, DateTime? DueDate);
public record UpdateCorrectiveActionRequest(string Title, string? Description, string? AssignedTo, DateTime? DueDate, string Status);
public record CloseCorrectiveActionRequest(string? ClosingNotes);

// ── AQL ───────────────────────────────────────────────────────────────────────
public record AqlSamplingRowDto(Guid Id, int LotSizeMin, int LotSizeMax, int SampleSize, int AcceptNumber, int RejectNumber);
public record AqlPlanDto(Guid Id, string Name, string AqlLevel, IReadOnlyList<AqlSamplingRowDto> Rows);
public record CreateAqlPlanRequest(string Name, string AqlLevel, List<CreateAqlRowRequest> Rows);
public record CreateAqlRowRequest(int LotSizeMin, int LotSizeMax, int SampleSize, int AcceptNumber, int RejectNumber);
public record AqlEvaluateRequest(int LotSize, int DefectsFound, Guid PlanId);
public record AqlEvaluationResult(int SampleSize, int AcceptNumber, int RejectNumber, string Decision);

// ── Templates ─────────────────────────────────────────────────────────────────
public record InspectionTemplateLineDto(Guid Id, string CheckPoint, string? Criteria, int SortOrder);
public record InspectionTemplateDto(Guid Id, string Name, Guid? ProductId, string? ProductName, Guid? SupplierId, string? SupplierName, string? Instructions, IReadOnlyList<InspectionTemplateLineDto> Lines, DateTime CreatedAt);
public record CreateTemplateLineRequest(string CheckPoint, string? Criteria, int SortOrder);
public record CreateTemplateRequest(string Name, Guid? ProductId, string? ProductName, Guid? SupplierId, string? SupplierName, string? Instructions, List<CreateTemplateLineRequest> Lines);

// ── NCR ───────────────────────────────────────────────────────────────────────
public record NcrDto(Guid Id, string NcrNumber, string Source, string Title, string? Description, Guid? InspectionId, string? ProductName, string Disposition, string Status, string? AssignedTo, DateTime? DueDate, string? ClosingNotes, DateTime? ClosedAt, DateTime CreatedAt);
public record CreateNcrRequest(string Source, string Title, string? Description, Guid? InspectionId, string? ProductName, string Disposition, string? AssignedTo, DateTime? DueDate);
public record UpdateNcrRequest(string Source, string Title, string? Description, string? ProductName, string Disposition, string Status, string? AssignedTo, DateTime? DueDate);

// ── Metrics ───────────────────────────────────────────────────────────────────
public record MonthlyQualityRow(int Month, string MonthName, int Total, int Passed, int Failed);
public record SupplierQualityRow(string SupplierName, int Total, int Passed, decimal PassRate);
public record ProductQualityRow(string ProductName, int TotalLines, int FailedLines, decimal FailRate);
public record QualityMetricsDto(
    int TotalInspections, int Passed, int Failed, int Pending,
    decimal PassRate, decimal FirstPassYield,
    int TotalNcrs, int OpenNcrs,
    int TotalCorrectiveActions, int OpenCas, int OverdueCas,
    IReadOnlyList<MonthlyQualityRow> ByMonth,
    IReadOnlyList<SupplierQualityRow> BySupplier,
    IReadOnlyList<ProductQualityRow> TopFailingProducts);

// ── Documents ─────────────────────────────────────────────────────────────────
public record QualityDocumentDto(Guid Id, string DocNumber, string Title, string DocType, string Revision, string Status, DateTime? EffectiveDate, DateTime? ReviewDate, string? ApprovedBy, string? Content, string? FilePath, DateTime CreatedAt, DateTime UpdatedAt);
public record CreateDocumentRequest(string Title, string DocType, string Revision, DateTime? EffectiveDate, DateTime? ReviewDate, string? ApprovedBy, string? Content, string? FilePath);
public record UpdateDocumentRequest(string Title, string DocType, string Revision, string Status, DateTime? EffectiveDate, DateTime? ReviewDate, string? ApprovedBy, string? Content, string? FilePath);

// ── Interface ─────────────────────────────────────────────────────────────────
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

    // AQL
    Task<IReadOnlyList<AqlPlanDto>> GetAqlPlans(CancellationToken ct);
    Task<Guid> CreateAqlPlan(Guid tenantId, CreateAqlPlanRequest request, CancellationToken ct);
    Task DeleteAqlPlan(Guid id, CancellationToken ct);
    Task<AqlEvaluationResult> EvaluateAql(Guid inspectionId, AqlEvaluateRequest request, CancellationToken ct);

    // Templates
    Task<IReadOnlyList<InspectionTemplateDto>> GetTemplates(CancellationToken ct);
    Task<Guid> CreateTemplate(Guid tenantId, CreateTemplateRequest request, CancellationToken ct);
    Task UpdateTemplate(Guid id, CreateTemplateRequest request, CancellationToken ct);
    Task DeleteTemplate(Guid id, CancellationToken ct);
    Task ApplyTemplate(Guid inspectionId, Guid templateId, CancellationToken ct);

    // NCR
    Task<IReadOnlyList<NcrDto>> GetNcrs(CancellationToken ct);
    Task<Guid> CreateNcr(Guid tenantId, CreateNcrRequest request, CancellationToken ct);
    Task UpdateNcr(Guid id, UpdateNcrRequest request, CancellationToken ct);
    Task CloseNcr(Guid id, string? closingNotes, CancellationToken ct);
    Task DeleteNcr(Guid id, CancellationToken ct);

    // Metrics
    Task<QualityMetricsDto> GetMetrics(int year, CancellationToken ct);

    // Documents
    Task<IReadOnlyList<QualityDocumentDto>> GetDocuments(string? type, string? status, CancellationToken ct);
    Task<QualityDocumentDto?> GetDocument(Guid id, CancellationToken ct);
    Task<Guid> CreateDocument(Guid tenantId, CreateDocumentRequest request, CancellationToken ct);
    Task UpdateDocument(Guid id, UpdateDocumentRequest request, CancellationToken ct);
    Task ChangeDocumentStatus(Guid id, string status, CancellationToken ct);
    Task DeleteDocument(Guid id, CancellationToken ct);
}
