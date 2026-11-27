using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Quality.Application;

public class QualityInspection : Entity
{
    public string ReferenceType { get; private set; } = null!; // PO / General
    public Guid? ReferenceId { get; private set; }
    public string InspectorName { get; private set; } = null!;
    public string Status { get; private set; } = "Pending"; // Pending/Passed/Failed
    public DateTime CreatedAt { get; private set; }
    public DateTime? InspectedAt { get; private set; }
    public string? Notes { get; private set; }
    public List<QualityInspectionLine> Lines { get; private set; } = [];
    public Guid? AqlPlanId { get; set; }
    public int? LotSize { get; set; }
    public int? SampleSize { get; set; }
    public int? DefectsFound { get; set; }
    public string? AqlDecision { get; set; }

    private QualityInspection() { }

    public static QualityInspection Create(Guid tenantId, string referenceType, Guid? referenceId, string inspectorName, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, ReferenceType = referenceType,
            ReferenceId = referenceId, InspectorName = inspectorName.Trim(), Notes = notes?.Trim(), CreatedAt = DateTime.UtcNow,
        };

    public void AddLine(Guid productId, string productName, int qty)
        => Lines.Add(QualityInspectionLine.Create(TenantId, Id, productId, productName, qty));

    public void Close(string result)
    {
        Status = result; // Passed / Failed
        InspectedAt = DateTime.UtcNow;
    }
}

public class QualityInspectionLine : Entity
{
    public Guid InspectionId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }
    public string Result { get; private set; } = "Pending"; // Pending/Pass/Fail
    public string? Notes { get; private set; }

    private QualityInspectionLine() { }

    public static QualityInspectionLine Create(Guid tenantId, Guid inspectionId, Guid productId, string productName, int qty)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, InspectionId = inspectionId,
            ProductId = productId, ProductName = productName, Qty = qty,
        };

    public void SetResult(string result, string? notes) { Result = result; Notes = notes?.Trim(); }
}
