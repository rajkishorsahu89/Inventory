using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Production.Application;

public class WorkCenter : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public int Capacity { get; private set; } = 1;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }

    private WorkCenter() { }

    public static WorkCenter Create(Guid tenantId, string name, string? description, int capacity)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, Name = name.Trim(), Description = description?.Trim(), Capacity = capacity, IsActive = true, CreatedAt = DateTime.UtcNow };

    public void Update(string name, string? description, int capacity)
    { Name = name.Trim(); Description = description?.Trim(); Capacity = capacity; }

    public void Toggle() => IsActive = !IsActive;
}

public class WorkOrderOperation : Entity
{
    public Guid WorkOrderId { get; private set; }
    public Guid WorkCenterId { get; private set; }
    public string WorkCenterName { get; private set; } = null!;
    public string OperationName { get; private set; } = null!;
    public decimal PlannedDurationHrs { get; private set; }
    public decimal? ActualDurationHrs { get; private set; }
    public int Sequence { get; private set; }
    public string Status { get; private set; } = "Pending"; // Pending/InProgress/Completed
    public DateTime CreatedAt { get; private set; }

    private WorkOrderOperation() { }

    public static WorkOrderOperation Create(Guid tenantId, Guid workOrderId, Guid workCenterId, string workCenterName, string operationName, decimal plannedDurationHrs, int sequence)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, WorkOrderId = workOrderId, WorkCenterId = workCenterId, WorkCenterName = workCenterName.Trim(), OperationName = operationName.Trim(), PlannedDurationHrs = plannedDurationHrs, Sequence = sequence, Status = "Pending", CreatedAt = DateTime.UtcNow };

    public void Complete(decimal actualHrs) { Status = "Completed"; ActualDurationHrs = actualHrs; }
}

public class WorkOrderScrap : Entity
{
    public Guid WorkOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public decimal Qty { get; private set; }
    public string Reason { get; private set; } = null!;
    public bool IsRework { get; private set; }
    public DateTime RecordedAt { get; private set; }

    private WorkOrderScrap() { }

    public static WorkOrderScrap Create(Guid tenantId, Guid workOrderId, Guid productId, string productName, decimal qty, string reason, bool isRework)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, WorkOrderId = workOrderId, ProductId = productId, ProductName = productName.Trim(), Qty = qty, Reason = reason.Trim(), IsRework = isRework, RecordedAt = DateTime.UtcNow };
}

public class WorkOrder : Entity
{
    public string WoNumber { get; private set; } = null!;
    public Guid BomId { get; private set; }
    public string BomNumber { get; private set; } = null!;
    public string ProductName { get; private set; } = null!;
    public decimal PlannedQty { get; private set; }
    public decimal? ActualQty { get; private set; }
    public string Status { get; private set; } = "Draft"; // Draft/InProgress/OnHold/Completed/Cancelled
    public string Priority { get; private set; } = "Normal"; // Low/Normal/High/Urgent
    public DateTime PlannedStartDate { get; private set; }
    public DateTime PlannedEndDate { get; private set; }
    public DateTime? ActualCompletionDate { get; private set; }
    public string? Notes { get; private set; }
    public decimal LabourCost { get; private set; }
    public decimal MaterialCost { get; private set; }
    public bool IsSubcontracted { get; private set; }
    public string? SubcontractorName { get; private set; }
    public string? SubcontractPORef { get; private set; }
    public int ProgressPct { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public List<WorkOrderLine> Lines { get; private set; } = [];

    private WorkOrder() { }

    public static WorkOrder Create(Guid tenantId, string woNumber, Guid bomId, string bomNumber, string productName,
        decimal plannedQty, DateTime plannedStartDate, DateTime plannedEndDate, string? notes,
        bool isSubcontracted = false, string? subcontractorName = null, string? subcontractPORef = null)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, WoNumber = woNumber,
            BomId = bomId, BomNumber = bomNumber, ProductName = productName.Trim(),
            PlannedQty = plannedQty, PlannedStartDate = plannedStartDate, PlannedEndDate = plannedEndDate,
            Notes = notes?.Trim(), Status = "Draft", Priority = "Normal", CreatedAt = DateTime.UtcNow,
            IsSubcontracted = isSubcontracted, SubcontractorName = subcontractorName?.Trim(), SubcontractPORef = subcontractPORef?.Trim(),
            ProgressPct = 0,
        };

    public void AddLine(Guid componentProductId, string componentName, decimal requiredQty)
        => Lines.Add(WorkOrderLine.Create(TenantId, Id, componentProductId, componentName, requiredQty));

    public void SetPriority(string priority) => Priority = priority;

    public void SetSubcontracting(bool isSubcontracted, string? subcontractorName, string? subcontractPORef)
    { IsSubcontracted = isSubcontracted; SubcontractorName = subcontractorName?.Trim(); SubcontractPORef = subcontractPORef?.Trim(); }

    public void UpdateProgress(int pct) => ProgressPct = Math.Clamp(pct, 0, 100);

    public void UpdateCosts(decimal labourCost, decimal materialCost)
    {
        LabourCost = labourCost;
        MaterialCost = materialCost;
    }

    public void Start()
    {
        if (Status == "Draft") Status = "InProgress";
    }

    public void Hold()
    {
        if (Status == "InProgress") Status = "OnHold";
    }

    public void Resume()
    {
        if (Status == "OnHold") Status = "InProgress";
    }

    public void Complete(decimal actualQty)
    {
        if (Status == "InProgress")
        {
            Status = "Completed";
            ActualQty = actualQty;
            ActualCompletionDate = DateTime.UtcNow;
            foreach (var l in Lines) l.Issue(l.RequiredQty);
        }
    }

    public void Cancel()
    {
        if (Status is "Draft" or "InProgress") Status = "Cancelled";
    }
}

public class WorkOrderLine : Entity
{
    public Guid WorkOrderId { get; private set; }
    public Guid ComponentProductId { get; private set; }
    public string ComponentName { get; private set; } = null!;
    public decimal RequiredQty { get; private set; }
    public decimal IssuedQty { get; private set; }

    private WorkOrderLine() { }

    public static WorkOrderLine Create(Guid tenantId, Guid workOrderId, Guid componentProductId, string componentName, decimal requiredQty)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, WorkOrderId = workOrderId,
            ComponentProductId = componentProductId, ComponentName = componentName.Trim(),
            RequiredQty = requiredQty, IssuedQty = 0,
        };

    public void Issue(decimal qty) => IssuedQty = qty;
}
