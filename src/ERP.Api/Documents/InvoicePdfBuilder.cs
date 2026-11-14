using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class InvoicePdfBuilder
{
    private readonly ISalesService _sales;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationProfileService _orgProfile;
    private readonly IOrganisationComplianceService _compliance;

    public InvoicePdfBuilder(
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

    public async Task<(byte[] Pdf, string InvoiceNumber, string? CustomerEmail)?> Build(Guid invoiceId, CancellationToken ct)
    {
        var inv        = await _sales.GetInvoice(invoiceId, ct);
        if (inv is null) return null;

        var so         = await _sales.GetOrder(inv.SoId, ct);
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

        var currency = string.IsNullOrWhiteSpace(so?.Currency) ? "INR" : so.Currency;

        var lines = so?.Lines
            .Select(l => new InvoicePdfLineModel(l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent, l.Qty * l.UnitPrice))
            .ToList<InvoicePdfLineModel>()
            ?? [new InvoicePdfLineModel("Services", 1, inv.TotalAmount, 0m, inv.TotalAmount)];

        var subTotal   = lines.Sum(l => l.LineTotal);
        var totalTax   = lines.Sum(l => l.TaxAmount);
        var grandTotal = subTotal + totalTax;

        var model = new InvoicePdfModel(
            OrganisationName: org?.Name ?? "Your Organisation",
            LogoBytes:        logoBytes,
            OrgAddress:       compliance?.RegisteredAddress,
            OrgPhone:         org?.Phone,
            OrgEmail:         org?.Email,
            OrgPan:           compliance?.Pan,
            InvoiceNumber:    inv.InvoiceNumber,
            InvoiceDate:      inv.InvoiceDate,
            DueDate:          inv.DueDate,
            CustomerName:     inv.CustomerName,
            CustomerEmail:    inv.CustomerEmail,
            CustomerPhone:    null, // phone not available on invoice DTO
            SoNumber:         inv.SoNumber,
            Lines:            lines,
            SubTotal:         subTotal,
            TotalTax:         totalTax,
            GrandTotal:       grandTotal,
            AmountPaid:       inv.AmountPaid,
            Status:           inv.Status,
            Currency:         currency);

        var pdf = new InvoiceDocument(model).GeneratePdf();
        return (pdf, inv.InvoiceNumber, inv.CustomerEmail);
    }
}
