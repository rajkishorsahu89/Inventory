using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class DeliveryNotePdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public DeliveryNotePdfBuilder(ISalesService sales, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string DeliveryNumber)?> Build(Guid deliveryId, CancellationToken ct)
    {
        var delivery = await _sales.GetDelivery(deliveryId, ct);
        if (delivery is null) return null;

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        // Fetch lines from the associated sales order
        var order = await _sales.GetOrder(delivery.SoId, ct);
        var lines = order?.Lines.Select(l => new DeliveryNoteLineModel(l.ProductName, l.Qty)).ToList()
                    ?? new List<DeliveryNoteLineModel>();

        var model = new DeliveryNotePdfModel(
            orgName,
            delivery.DeliveryNumber,
            delivery.SoNumber,
            delivery.ScheduledDate,
            delivery.CustomerName,
            delivery.DeliveryAddress,
            delivery.TrackingNumber,
            delivery.Notes,
            lines);

        var pdf = new DeliveryNoteDocument(model).GeneratePdf();
        return (pdf, delivery.DeliveryNumber);
    }
}
