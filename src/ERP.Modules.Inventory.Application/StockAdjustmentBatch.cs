using System.Text.Json;
using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class StockAdjustmentBatchLine
{
    public Guid Id { get; private set; }
    public Guid BatchId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public string MovementType { get; private set; } = null!;
    public int Quantity { get; private set; }
    public string? Note { get; private set; }

    private StockAdjustmentBatchLine() { }

    public static StockAdjustmentBatchLine Create(Guid batchId, Guid productId, string productName, string movementType, int quantity, string? note)
        => new() { Id = Guid.NewGuid(), BatchId = batchId, ProductId = productId, ProductName = productName.Trim(), MovementType = movementType, Quantity = quantity, Note = note?.Trim() };
}

public class StockAdjustmentBatch : Entity
{
    public string BatchRef { get; private set; } = null!;
    public string Status { get; private set; } = "PendingApproval"; // PendingApproval / Approved / Rejected
    public string SubmittedBy { get; private set; } = null!;
    public Guid? SubmittedByUserId { get; private set; }
    public string? ApprovedBy { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? DesignatedApproversJson { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    private readonly List<StockAdjustmentBatchLine> _lines = [];
    public IReadOnlyList<StockAdjustmentBatchLine> Lines => _lines.AsReadOnly();

    private StockAdjustmentBatch() { }

    public string[] GetDesignatedApprovers()
        => string.IsNullOrEmpty(DesignatedApproversJson) ? [] : JsonSerializer.Deserialize<string[]>(DesignatedApproversJson) ?? [];

    public static StockAdjustmentBatch Create(Guid tenantId, string batchRef, string submittedBy,
        IEnumerable<(Guid ProductId, string ProductName, string MovementType, int Quantity, string? Note)> lines,
        IEnumerable<string>? designatedApprovers = null, Guid? submittedByUserId = null)
    {
        var approverList = designatedApprovers?.ToArray() ?? [];
        var batch = new StockAdjustmentBatch
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            BatchRef = batchRef, SubmittedBy = submittedBy, SubmittedByUserId = submittedByUserId,
            Status = "PendingApproval", SubmittedAt = DateTime.UtcNow,
            DesignatedApproversJson = approverList.Length > 0 ? JsonSerializer.Serialize(approverList) : null,
        };
        foreach (var (pid, pname, mt, qty, note) in lines)
            batch._lines.Add(StockAdjustmentBatchLine.Create(batch.Id, pid, pname, mt, qty, note));
        return batch;
    }

    public void Approve(string approvedBy) { Status = "Approved"; ApprovedBy = approvedBy; ReviewedAt = DateTime.UtcNow; }
    public void Reject(string reason) { Status = "Rejected"; RejectionReason = reason?.Trim(); ReviewedAt = DateTime.UtcNow; }
    public void ReassignApprovers(IEnumerable<string> approvers)
    {
        var list = approvers.ToArray();
        DesignatedApproversJson = list.Length > 0 ? JsonSerializer.Serialize(list) : null;
    }
}
