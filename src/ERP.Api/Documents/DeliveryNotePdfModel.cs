namespace ERP.Api.Documents;

public record DeliveryNoteLineModel(string ProductName, int Qty);

public record DeliveryNotePdfModel(
    string OrganisationName,
    string DeliveryNumber,
    string SoNumber,
    DateTime ScheduledDate,
    string CustomerName,
    string? DeliveryAddress,
    string? TrackingNumber,
    string? Notes,
    IReadOnlyList<DeliveryNoteLineModel> Lines);
