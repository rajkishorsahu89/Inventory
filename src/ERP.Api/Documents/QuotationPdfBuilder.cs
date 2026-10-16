using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class QuotationPdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;

    public QuotationPdfBuilder(ISalesService sales, ITenantContext tenantContext, IOrganisationDirectory organisationDirectory)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
    }

    public async Task<(byte[] Pdf, string QuoteNumber)?> Build(Guid quotationId, CancellationToken ct)
    {
        var q = await _sales.GetQuotation(quotationId, ct);
        if (q is null)
            return null;

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, ct) ?? "Your Organisation";

        var lines = q.Lines.Select(l => new QuotationPdfLineModel(l.ProductName, l.Qty, l.UnitPrice, l.Qty * l.UnitPrice)).ToList();

        var model = new QuotationPdfModel(
            orgName,
            q.QuoteNumber,
            q.QuoteDate,
            q.ExpiryDate,
            q.CustomerName,
            q.CustomerEmail,
            q.CustomerPhone,
            lines,
            lines.Sum(l => l.LineTotal),
            q.Status,
            q.Notes);

        var pdf = new QuotationDocument(model).GeneratePdf();
        return (pdf, q.QuoteNumber);
    }
}
