using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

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
