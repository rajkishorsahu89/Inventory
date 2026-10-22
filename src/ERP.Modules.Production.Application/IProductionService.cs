namespace ERP.Modules.Production.Application;

public record BomLineDto(Guid Id, Guid ComponentProductId, string ComponentName, decimal Qty, string Unit, string? Notes);
public record BomDto(Guid Id, string BomNumber, Guid ProductId, string ProductName, decimal OutputQty, string Unit, bool IsActive, DateTime CreatedAt, IReadOnlyList<BomLineDto> Lines);
public record CreateBomLineRequest(Guid ComponentProductId, string ComponentName, decimal Qty, string Unit, string? Notes);
public record CreateBomRequest(Guid ProductId, string ProductName, decimal OutputQty, string Unit, List<CreateBomLineRequest> Lines);

public record WorkOrderLineDto(Guid Id, Guid ComponentProductId, string ComponentName, decimal RequiredQty, decimal IssuedQty);
public record WorkOrderDto(Guid Id, string WoNumber, Guid BomId, string BomNumber, string ProductName,
    decimal PlannedQty, decimal? ActualQty, string Status, string Priority,
    DateTime PlannedStartDate, DateTime PlannedEndDate,
    DateTime? ActualCompletionDate, string? Notes,
    decimal LabourCost, decimal MaterialCost,
    DateTime CreatedAt, IReadOnlyList<WorkOrderLineDto> Lines);
public record CreateWorkOrderRequest(Guid BomId, decimal PlannedQty, DateTime PlannedStartDate, DateTime PlannedEndDate, string? Notes, string Priority = "Normal");
public record CompleteWorkOrderRequest(decimal ActualQty);
public record UpdateWorkOrderCostsRequest(decimal LabourCost, decimal MaterialCost);
public record IssueWorkOrderMaterialsRequest(Guid LineId, Guid ComponentProductId, decimal Qty);
public record UpdateBomRequest(Guid ProductId, string ProductName, decimal OutputQty, string Unit, List<CreateBomLineRequest> Lines);

public interface IProductionService
{
    Task<IReadOnlyList<BomDto>> GetBoms(CancellationToken ct);
    Task<BomDto?> GetBom(Guid id, CancellationToken ct);
    Task<Guid> CreateBom(Guid tenantId, CreateBomRequest request, CancellationToken ct);
    Task UpdateBom(Guid id, UpdateBomRequest request, CancellationToken ct);
    Task ToggleBom(Guid id, CancellationToken ct);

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
}
