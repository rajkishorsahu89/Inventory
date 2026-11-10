using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class DeliveryLine : Entity
{
    public Guid DeliveryId { get; private set; }
    public Guid SoLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int OrderedQty { get; private set; }
    public int DeliveredQty { get; private set; }

    private DeliveryLine() { }

    public static DeliveryLine Create(Guid tenantId, Guid deliveryId, Guid soLineId, Guid productId, string productName, int orderedQty, int deliveredQty)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, DeliveryId = deliveryId,
            SoLineId = soLineId, ProductId = productId, ProductName = productName,
            OrderedQty = orderedQty, DeliveredQty = deliveredQty,
        };
}

public class Delivery : Entity
{
    public string DeliveryNumber { get; private set; } = null!;
    public Guid SoId { get; private set; }
    public string SoNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string? DeliveryAddress { get; private set; }
    public DateTime ScheduledDate { get; private set; }
    public DateTime? ActualDate { get; private set; }
    public string Status { get; private set; } = "Pending";
    public string? TrackingNumber { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<DeliveryLine> _lines = [];
    public IReadOnlyList<DeliveryLine> Lines => _lines.AsReadOnly();

    private Delivery() { }

    public static Delivery Create(Guid tenantId, string deliveryNumber, Guid soId, string soNumber,
        string customerName, string? deliveryAddress, DateTime scheduledDate, string? trackingNumber, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, DeliveryNumber = deliveryNumber,
            SoId = soId, SoNumber = soNumber, CustomerName = customerName,
            DeliveryAddress = deliveryAddress, ScheduledDate = scheduledDate,
            TrackingNumber = trackingNumber, Notes = notes, CreatedAt = DateTime.UtcNow,
        };

    public void AddLine(Guid tenantId, Guid soLineId, Guid productId, string productName, int orderedQty, int deliveredQty)
        => _lines.Add(DeliveryLine.Create(tenantId, Id, soLineId, productId, productName, orderedQty, deliveredQty));

    public void Dispatch(string? trackingNumber)
    {
        if (Status == "Pending") { Status = "Dispatched"; if (trackingNumber != null) TrackingNumber = trackingNumber; }
    }

    public void MarkDelivered()
    {
        if (Status == "Dispatched") { Status = "Delivered"; ActualDate = DateTime.UtcNow; }
    }

    public void Cancel()
    {
        if (Status is "Pending" or "Dispatched") Status = "Cancelled";
    }
}
