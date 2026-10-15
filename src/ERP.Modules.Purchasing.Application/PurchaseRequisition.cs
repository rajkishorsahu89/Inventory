using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class PurchaseRequisition : Entity
{
    public string ReqNumber { get; private set; } = null!;
    public string RequestedBy { get; private set; } = null!;
    public string Department { get; private set; } = null!;
    public DateTime RequestDate { get; private set; }
    public string Status { get; private set; } = "Draft";
    public string? Notes { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<PurchaseRequisitionLine> _lines = new();
    public IReadOnlyList<PurchaseRequisitionLine> Lines => _lines.AsReadOnly();

    private PurchaseRequisition() { }

    public static PurchaseRequisition Create(Guid tenantId, string reqNumber, string requestedBy, string department, string? notes)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, ReqNumber = reqNumber, RequestedBy = requestedBy, Department = department, Notes = notes, RequestDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow };

    public void AddLine(Guid tenantId, Guid? productId, string productName, int qty, decimal estimatedUnitPrice, string? notes)
        => _lines.Add(PurchaseRequisitionLine.Create(tenantId, Id, productId, productName, qty, estimatedUnitPrice, notes));

    public void Submit() { if (Status == "Draft") Status = "Submitted"; }
    public void Approve() { if (Status == "Submitted") Status = "Approved"; }
    public void Reject(string reason) { if (Status == "Submitted") { Status = "Rejected"; RejectionReason = reason; } }
    public void MarkConverted() { if (Status == "Approved") Status = "Converted"; }
}

public class PurchaseRequisitionLine : Entity
{
    public Guid RequisitionId { get; set; }
    public Guid? ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int Qty { get; set; }
    public decimal EstimatedUnitPrice { get; set; }
    public string? Notes { get; set; }

    internal static PurchaseRequisitionLine Create(Guid tenantId, Guid requisitionId, Guid? productId, string productName, int qty, decimal estimatedUnitPrice, string? notes)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, RequisitionId = requisitionId, ProductId = productId, ProductName = productName, Qty = qty, EstimatedUnitPrice = estimatedUnitPrice, Notes = notes };
}
