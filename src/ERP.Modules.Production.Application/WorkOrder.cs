using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Production.Application;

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
    public DateTime CreatedAt { get; private set; }
    public List<WorkOrderLine> Lines { get; private set; } = [];

    private WorkOrder() { }

    public static WorkOrder Create(Guid tenantId, string woNumber, Guid bomId, string bomNumber, string productName,
        decimal plannedQty, DateTime plannedStartDate, DateTime plannedEndDate, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, WoNumber = woNumber,
            BomId = bomId, BomNumber = bomNumber, ProductName = productName.Trim(),
            PlannedQty = plannedQty, PlannedStartDate = plannedStartDate, PlannedEndDate = plannedEndDate,
            Notes = notes?.Trim(), Status = "Draft", Priority = "Normal", CreatedAt = DateTime.UtcNow,
        };

    public void AddLine(Guid componentProductId, string componentName, decimal requiredQty)
        => Lines.Add(WorkOrderLine.Create(TenantId, Id, componentProductId, componentName, requiredQty));

    public void SetPriority(string priority) => Priority = priority;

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
