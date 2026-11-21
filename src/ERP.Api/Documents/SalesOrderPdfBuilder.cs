using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class SalesOrderPdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationProfileService _orgProfile;
    private readonly IOrganisationComplianceService _compliance;
    private readonly IHttpClientFactory _httpClientFactory;

    public SalesOrderPdfBuilder(
        ISalesService sales,
        ITenantContext tenantContext,
        IOrganisationProfileService orgProfile,
        IOrganisationComplianceService compliance,
        IHttpClientFactory httpClientFactory)
    {
        _sales = sales;
        _tenantContext = tenantContext;
        _orgProfile = orgProfile;
        _compliance = compliance;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<(byte[] Pdf, string SoNumber)?> Build(Guid orderId, CancellationToken ct, bool isProforma = false)
    {
        var order = await _sales.GetOrder(orderId, ct);
        if (order is null) return null;

        var org        = await _orgProfile.Get(_tenantContext.TenantId, ct);
        var compliance = await _compliance.Get(_tenantContext.TenantId, ct);

        byte[]? logoBytes = null;
        if (!string.IsNullOrWhiteSpace(org?.LogoUrl))
        {
            var url = org.LogoUrl;
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                // Stored as a base64 data URI — decode directly, no HTTP needed
                var commaIdx = url.IndexOf(',');
                if (commaIdx >= 0)
                    try { logoBytes = Convert.FromBase64String(url[(commaIdx + 1)..]); } catch { }
            }
            else
            {
                try
                {
                    var http = _httpClientFactory.CreateClient();
                    logoBytes = await http.GetByteArrayAsync(url, ct);
                }
                catch { /* non-critical */ }
            }
        }

        var currency = string.IsNullOrWhiteSpace(order.Currency) ? "INR" : order.Currency;
        var lines = order.Lines
            .Select(l => new SalesOrderPdfLineModel(l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent, l.Qty * l.UnitPrice))
            .ToList();

        var subTotal   = lines.Sum(l => l.LineTotal);
        var totalTax   = lines.Sum(l => l.TaxAmount);
        var grandTotal = subTotal + totalTax;

        var model = new SalesOrderPdfModel(
            OrganisationName: org?.Name ?? "Your Organisation",
            LogoUrl:          org?.LogoUrl,
            LogoBytes:        logoBytes,
            OrgAddress:       compliance?.RegisteredAddress,
            OrgPhone:         org?.Phone,
            OrgEmail:         org?.Email,
            OrgPan:           compliance?.Pan,
            SoNumber:         order.SoNumber,
            OrderDate:        order.OrderDate,
            CustomerName:     order.CustomerName,
            CustomerEmail:    order.CustomerEmail,
            CustomerPhone:    order.CustomerPhone,
            Lines:            lines,
            SubTotal:         subTotal,
            TotalTax:         totalTax,
            GrandTotal:       grandTotal,
            Status:           order.Status,
            Notes:            order.Notes,
            Currency:         currency,
            IsProforma:       isProforma);

        var pdf = new SalesOrderDocument(model).GeneratePdf();
        return (pdf, order.SoNumber);
    }
}
