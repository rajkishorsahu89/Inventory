using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Purchasing.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class PurchaseOrderPdfBuilder
{
    private readonly IPurchasingService _purchasing;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public PurchaseOrderPdfBuilder(IPurchasingService purchasing, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _purchasing = purchasing;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string PoNumber)?> Build(Guid orderId, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(orderId, ct);
        if (order is null)
            return null;

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var lines = order.Lines.Select(l => new PurchaseOrderPdfLineModel(l.ProductName, l.OrderedQty, l.UnitPrice, l.OrderedQty * l.UnitPrice)).ToList();

        var model = new PurchaseOrderPdfModel(
            orgName,
            order.PoNumber,
            order.OrderDate,
            order.ExpectedDate,
            order.SupplierName,
            lines,
            lines.Sum(l => l.LineTotal),
            order.Status,
            order.Notes);

        var pdf = new PurchaseOrderDocument(model).GeneratePdf();
        return (pdf, order.PoNumber);
    }
}
