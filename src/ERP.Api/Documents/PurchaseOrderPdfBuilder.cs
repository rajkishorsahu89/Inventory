using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Purchasing.Application;
using ERP.Platform.Organisations;
using QuestPDF.Fluent;

namespace ERP.Api.Documents;

public class PurchaseOrderPdfBuilder
{
    private readonly IPurchasingService _purchasing;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationProfileService _orgProfile;
    private readonly IOrganisationComplianceService _compliance;

    public PurchaseOrderPdfBuilder(
        IPurchasingService purchasing,
        ITenantContext tenantContext,
        IOrganisationProfileService orgProfile,
        IOrganisationComplianceService compliance)
    {
        _purchasing = purchasing;
        _tenantContext = tenantContext;
        _orgProfile = orgProfile;
        _compliance = compliance;
    }

    public async Task<(byte[] Pdf, string PoNumber)?> Build(Guid orderId, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(orderId, ct);
        if (order is null) return null;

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

        // Try to get supplier email
        string? supplierEmail = null;
        try
        {
            var suppliers = await _purchasing.GetSuppliers(ct);
            supplierEmail = suppliers.FirstOrDefault(s => s.Id == order.SupplierId)?.Email;
        }
        catch { }

        var currency = string.IsNullOrWhiteSpace(order.Currency) ? "INR" : order.Currency;

        var lines = order.Lines
            .Select(l => new PurchaseOrderPdfLineModel(l.ProductName, l.OrderedQty, l.UnitPrice, l.TaxRatePercent, l.OrderedQty * l.UnitPrice))
            .ToList();

        var subTotal   = lines.Sum(l => l.LineTotal);
        var totalTax   = lines.Sum(l => l.TaxAmount);
        var grandTotal = subTotal + totalTax;

        var model = new PurchaseOrderPdfModel(
            OrganisationName: org?.Name ?? "Your Organisation",
            LogoBytes:        logoBytes,
            OrgAddress:       compliance?.RegisteredAddress,
            OrgPhone:         org?.Phone,
            OrgEmail:         org?.Email,
            OrgPan:           compliance?.Pan,
            PoNumber:         order.PoNumber,
            OrderDate:        order.OrderDate,
            ExpectedDate:     order.ExpectedDate,
            SupplierName:     order.SupplierName,
            SupplierEmail:    supplierEmail,
            Lines:            lines,
            SubTotal:         subTotal,
            TotalTax:         totalTax,
            GrandTotal:       grandTotal,
            Status:           order.Status,
            Notes:            order.Notes,
            Currency:         currency);

        var pdf = new PurchaseOrderDocument(model).GeneratePdf();
        return (pdf, order.PoNumber);
    }
}
