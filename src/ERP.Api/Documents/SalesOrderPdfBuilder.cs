using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class SalesOrderPdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public SalesOrderPdfBuilder(ISalesService sales, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string SoNumber)?> Build(Guid orderId, CancellationToken ct)
    {
        var order = await _sales.GetOrder(orderId, ct);
        if (order is null)
            return null;

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var lines = order.Lines.Select(l => new SalesOrderPdfLineModel(l.ProductName, l.Qty, l.UnitPrice, l.Qty * l.UnitPrice)).ToList();

        var model = new SalesOrderPdfModel(
            orgName,
            order.SoNumber,
            order.OrderDate,
            order.CustomerName,
            order.CustomerEmail,
            order.CustomerPhone,
            lines,
            lines.Sum(l => l.LineTotal),
            order.Status,
            order.Notes);

        var pdf = new SalesOrderDocument(model).GeneratePdf();
        return (pdf, order.SoNumber);
    }
}
