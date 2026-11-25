namespace ERP.Modules.Production.Application;

public record BomLineDto(Guid Id, Guid ComponentProductId, string ComponentName, decimal Qty, string Unit, string? Notes);
public record BomDto(Guid Id, string BomNumber, Guid ProductId, string ProductName, decimal OutputQty, string Unit, bool IsActive, DateTime CreatedAt, IReadOnlyList<BomLineDto> Lines);
public record CreateBomLineRequest(Guid ComponentProductId, string ComponentName, decimal Qty, string Unit, string? Notes);
public record CreateBomRequest(Guid ProductId, string ProductName, decimal OutputQty, string Unit, List<CreateBomLineRequest> Lines);

public record WorkOrderLineDto(Guid Id, Guid ComponentProductId, string ComponentName, decimal RequiredQty, decimal IssuedQty);

public record WorkOrderOperationDto(Guid Id, Guid WorkCenterId, string WorkCenterName, string OperationName, decimal PlannedDurationHrs, decimal? ActualDurationHrs, int Sequence, string Status);
public record WorkOrderScrapDto(Guid Id, Guid ProductId, string ProductName, decimal Qty, string Reason, bool IsRework, DateTime RecordedAt);

public record WorkOrderDto(Guid Id, string WoNumber, Guid BomId, string BomNumber, string ProductName,
    decimal PlannedQty, decimal? ActualQty, string Status, string Priority,
    DateTime PlannedStartDate, DateTime PlannedEndDate,
    DateTime? ActualCompletionDate, string? Notes,
    decimal LabourCost, decimal MaterialCost,
    bool IsSubcontracted, string? SubcontractorName, string? SubcontractPORef,
    int ProgressPct,
    DateTime CreatedAt,
    IReadOnlyList<WorkOrderLineDto> Lines,
    IReadOnlyList<WorkOrderOperationDto> Operations,
    IReadOnlyList<WorkOrderScrapDto> Scraps);

public record CreateWorkOrderRequest(Guid BomId, decimal PlannedQty, DateTime PlannedStartDate, DateTime PlannedEndDate, string? Notes, string Priority = "Normal",
    bool IsSubcontracted = false, string? SubcontractorName = null, string? SubcontractPORef = null);
public record CompleteWorkOrderRequest(decimal ActualQty);
public record UpdateWorkOrderCostsRequest(decimal LabourCost, decimal MaterialCost);
public record IssueWorkOrderMaterialsRequest(Guid LineId, Guid ComponentProductId, decimal Qty);
public record UpdateBomRequest(Guid ProductId, string ProductName, decimal OutputQty, string Unit, List<CreateBomLineRequest> Lines);
public record UpdateWorkOrderProgressRequest(int ProgressPct);

public record WorkCenterDto(Guid Id, string Name, string? Description, int Capacity, bool IsActive, DateTime CreatedAt);
public record CreateWorkCenterRequest(string Name, string? Description, int Capacity);

public record AddWorkOrderOperationRequest(Guid WorkCenterId, string OperationName, decimal PlannedDurationHrs, int Sequence);
public record CompleteOperationRequest(decimal ActualDurationHrs);

public record RecordScrapRequest(Guid ProductId, string ProductName, decimal Qty, string Reason, bool IsRework);

public record MrpSuggestionDto(Guid BomId, string BomNumber, Guid ProductId, string ProductName, decimal SuggestedQty, int CurrentStock, string Reason);

public record WorkCenterUtilisationDto(Guid WorkCenterId, string WorkCenterName, int Capacity, decimal PlannedHrs, decimal ActualHrs, decimal UtilisationPct);

public interface IProductionService
{
    // BOMs
    Task<IReadOnlyList<BomDto>> GetBoms(CancellationToken ct);
    Task<BomDto?> GetBom(Guid id, CancellationToken ct);
    Task<Guid> CreateBom(Guid tenantId, CreateBomRequest request, CancellationToken ct);
    Task UpdateBom(Guid id, UpdateBomRequest request, CancellationToken ct);
    Task ToggleBom(Guid id, CancellationToken ct);

    // Work Orders
    Task<IReadOnlyList<WorkOrderDto>> GetWorkOrders(CancellationToken ct);
    Task<WorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct);
    Task StartWorkOrder(Guid id, CancellationToken ct);
    Task HoldWorkOrder(Guid id, CancellationToken ct);
    Task ResumeWorkOrder(Guid id, CancellationToken ct);
    Task CompleteWorkOrder(Guid id, CompleteWorkOrderRequest request, CancellationToken ct);
    Task CancelWorkOrder(Guid id, CancellationToken ct);
    Task UpdateWorkOrderCosts(Guid id, UpdateWorkOrderCostsRequest request, CancellationToken ct);
    Task IssueMaterials(Guid woId, IssueWorkOrderMaterialsRequest request, CancellationToken ct);
    Task UpdateWorkOrderProgress(Guid id, UpdateWorkOrderProgressRequest request, CancellationToken ct);

    // Work Centers
    Task<IReadOnlyList<WorkCenterDto>> GetWorkCenters(CancellationToken ct);
    Task<Guid> CreateWorkCenter(Guid tenantId, CreateWorkCenterRequest request, CancellationToken ct);
    Task UpdateWorkCenter(Guid id, CreateWorkCenterRequest request, CancellationToken ct);
    Task ToggleWorkCenter(Guid id, CancellationToken ct);
    Task DeleteWorkCenter(Guid id, CancellationToken ct);

    // Operations (per WO)
    Task<IReadOnlyList<WorkOrderOperationDto>> GetWorkOrderOperations(Guid woId, CancellationToken ct);
    Task<Guid> AddWorkOrderOperation(Guid woId, Guid tenantId, AddWorkOrderOperationRequest request, CancellationToken ct);
    Task CompleteWorkOrderOperation(Guid woId, Guid operationId, CompleteOperationRequest request, CancellationToken ct);
    Task DeleteWorkOrderOperation(Guid woId, Guid operationId, CancellationToken ct);

    // Scrap / Rework
    Task<IReadOnlyList<WorkOrderScrapDto>> GetWorkOrderScraps(Guid woId, CancellationToken ct);
    Task RecordScrap(Guid woId, Guid tenantId, RecordScrapRequest request, CancellationToken ct);

    // MRP
    Task<IReadOnlyList<MrpSuggestionDto>> RunMrp(Guid tenantId, CancellationToken ct);

    // Capacity
    Task<IReadOnlyList<WorkCenterUtilisationDto>> GetCapacityReport(CancellationToken ct);
}
