using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class InvoicePdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public InvoicePdfBuilder(ISalesService sales, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string InvoiceNumber, string? CustomerEmail)?> Build(Guid invoiceId, CancellationToken ct)
    {
        var inv = await _sales.GetInvoice(invoiceId, ct);
        if (inv is null)
            return null;

        var so = await _sales.GetOrder(inv.SoId, ct);
        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var lines = so?.Lines.Select(l => new InvoicePdfLineModel(l.ProductName, l.Qty, l.UnitPrice, l.Qty * l.UnitPrice)).ToList()
            ?? [new InvoicePdfLineModel("Services", 1, inv.TotalAmount, inv.TotalAmount)];

        var model = new InvoicePdfModel(
            orgName,
            inv.InvoiceNumber,
            inv.InvoiceDate,
            inv.DueDate,
            inv.CustomerName,
            inv.CustomerEmail,
            inv.SoNumber,
            lines,
            inv.TotalAmount,
            inv.AmountPaid,
            inv.Status);

        var pdf = new InvoiceDocument(model).GeneratePdf();
        return (pdf, inv.InvoiceNumber, inv.CustomerEmail);
    }
}
