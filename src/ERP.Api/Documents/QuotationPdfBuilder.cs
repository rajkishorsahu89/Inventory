using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class QuotationPdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationProfileService _orgProfile;
    private readonly IOrganisationComplianceService _compliance;

    public QuotationPdfBuilder(
        ISalesService sales,
        ITenantContext tenantContext,
        IOrganisationProfileService orgProfile,
        IOrganisationComplianceService compliance)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _orgProfile = orgProfile;
        _compliance = compliance;
    }

    public async Task<(byte[] Pdf, string QuoteNumber)?> Build(Guid quotationId, CancellationToken ct)
    {
        var q = await _sales.GetQuotation(quotationId, ct);
        if (q is null) return null;

        var org        = await _orgProfile.Get(_tenantContext.TenantId, ct);
        var compliance = await _compliance.Get(_tenantContext.TenantId, ct);

        byte[]? logoBytes = null;
        if (!string.IsNullOrWhiteSpace(org?.LogoUrl))
        {
            var url = org.LogoUrl;
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var comma = url.IndexOf(',');
                if (comma >= 0)
                    try { logoBytes = Convert.FromBase64String(url[(comma + 1)..]); } catch { }
            }
        }

        var currency = "INR";
        var lines = q.Lines
            .Select(l => new QuotationPdfLineModel(l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent, l.Qty * l.UnitPrice))
            .ToList();

        var subTotal   = lines.Sum(l => l.LineTotal);
        var totalTax   = lines.Sum(l => l.TaxAmount);
        var grandTotal = subTotal + totalTax;

        var model = new QuotationPdfModel(
            OrganisationName: org?.Name ?? "Your Organisation",
            LogoBytes:        logoBytes,
            OrgAddress:       compliance?.RegisteredAddress,
            OrgPhone:         org?.Phone,
            OrgEmail:         org?.Email,
            OrgPan:           compliance?.Pan,
            QuoteNumber:      q.QuoteNumber,
            QuoteDate:        q.QuoteDate,
            ExpiryDate:       q.ExpiryDate,
            CustomerName:     q.CustomerName,
            CustomerEmail:    q.CustomerEmail,
            CustomerPhone:    q.CustomerPhone,
            Lines:            lines,
            SubTotal:         subTotal,
            TotalTax:         totalTax,
            GrandTotal:       grandTotal,
            Status:           q.Status,
            Notes:            q.Notes,
            Currency:         currency);

        var pdf = new QuotationDocument(model).GeneratePdf();
        return (pdf, q.QuoteNumber);
    }
}
