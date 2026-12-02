using System.Text;
using System.Text.Json;

namespace ERP.Modules.Reports.Infrastructure.Persistence;

public static class ReportHtmlBuilder
{
    private static readonly Dictionary<string, string> TypeLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SalesReport"]        = "Sales Report",
        ["PurchaseReport"]     = "Purchase Report",
        ["InventoryReport"]    = "Inventory Report",
        ["StockReport"]        = "Stock Movement Report",
        ["FinanceReport"]      = "Finance / P&L Report",
        ["HRReport"]           = "HR Summary Report",
        ["PayrollReport"]      = "Payroll Report",
        ["SubscriptionReport"] = "Subscription Revenue Report",
        ["ProjectReport"]      = "Project Status Report",
        ["CustomReport"]       = "Custom Report",
    };

    public static string GetLabel(string reportType)
        => TypeLabels.TryGetValue(reportType, out var label) ? label : reportType;

    public static string BuildPreview(string reportType, string? parametersJson, DateTime generatedAt)
    {
        var label = GetLabel(reportType);
        var paramBlock = BuildParamBlock(parametersJson);
        var rows = BuildSampleRows(reportType);
        return Wrap(label, $"Preview generated {generatedAt:d MMM yyyy, HH:mm} UTC &mdash; sample data only",
            paramBlock, rows, "This is a preview with representative sample data. The delivered report will contain your live data at the scheduled time.");
    }

    public static string BuildDelivery(string name, string reportType, string? parametersJson, DateTime generatedAt)
    {
        var label = GetLabel(reportType);
        var paramBlock = BuildParamBlock(parametersJson);
        var rows = BuildSampleRows(reportType);
        return Wrap($"{name} — {label}", $"Generated {generatedAt:d MMM yyyy, HH:mm} UTC",
            paramBlock, rows, "Log in to your ERP system for interactive reports with live filtering and drill-down.");
    }

    private static string Wrap(string heading, string meta, string paramBlock, string contentRows, string notice)
    {
        var style = "<style>" +
            "body{font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;color:#1e293b;padding:24px;max-width:700px;margin:auto}" +
            "h2{font-size:20px;font-weight:700;margin:0 0 4px}" +
            ".meta{font-size:12px;color:#94a3b8;margin-bottom:20px}" +
            ".params{background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:12px 16px;margin-bottom:20px;font-size:13px}" +
            ".params span{font-weight:600;color:#64748b;text-transform:uppercase;font-size:10px;letter-spacing:.05em;display:block;margin-bottom:2px}" +
            "table{width:100%;border-collapse:collapse;font-size:13px}" +
            "th{text-align:left;font-size:10px;font-weight:700;color:#94a3b8;text-transform:uppercase;letter-spacing:.06em;padding:8px 12px;border-bottom:2px solid #e2e8f0}" +
            "td{padding:10px 12px;border-bottom:1px solid #f1f5f9}" +
            ".badge{display:inline-block;padding:2px 8px;border-radius:999px;font-size:11px;font-weight:600}" +
            ".green{background:#dcfce7;color:#16a34a}.blue{background:#dbeafe;color:#2563eb}.amber{background:#fef3c7;color:#d97706}" +
            ".notice{margin-top:20px;font-size:12px;color:#94a3b8;border-top:1px solid #e2e8f0;padding-top:12px}" +
            "</style>";

        return $"<html><head><meta charset=\"utf-8\">{style}</head><body>" +
               $"<h2>{heading}</h2>" +
               $"<p class=\"meta\">{meta}</p>" +
               paramBlock +
               contentRows +
               $"<p class=\"notice\">{notice}</p>" +
               "</body></html>";
    }

    private static string BuildParamBlock(string? parametersJson)
    {
        if (string.IsNullOrWhiteSpace(parametersJson)) return "";
        try
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(parametersJson);
            if (dict is null || dict.Count == 0) return "";
            var sb = new StringBuilder("<div class=\"params\">");
            foreach (var (k, v) in dict)
                if (!string.IsNullOrWhiteSpace(v))
                    sb.Append($"<span>{k}</span>{v}<br/>");
            sb.Append("</div>");
            return sb.ToString();
        }
        catch { return ""; }
    }

    private static string BuildSampleRows(string reportType) => reportType switch
    {
        "SalesReport" =>
            "<table><thead><tr><th>Customer</th><th>Order</th><th>Amount</th><th>Status</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Acme Corp</td><td>SO-1042</td><td>&#8377; 1,24,500</td><td><span class=\"badge green\">Confirmed</span></td></tr>" +
            "<tr><td>Globex Ltd</td><td>SO-1043</td><td>&#8377; 87,200</td><td><span class=\"badge blue\">Shipped</span></td></tr>" +
            "<tr><td>Initech</td><td>SO-1044</td><td>&#8377; 2,10,000</td><td><span class=\"badge amber\">Pending</span></td></tr>" +
            "</tbody></table>",

        "PurchaseReport" =>
            "<table><thead><tr><th>Vendor</th><th>PO</th><th>Amount</th><th>Status</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Supplier A</td><td>PO-0211</td><td>&#8377; 56,000</td><td><span class=\"badge green\">Received</span></td></tr>" +
            "<tr><td>Supplier B</td><td>PO-0212</td><td>&#8377; 1,02,400</td><td><span class=\"badge amber\">Partial</span></td></tr>" +
            "<tr><td>Supplier C</td><td>PO-0213</td><td>&#8377; 73,800</td><td><span class=\"badge blue\">Ordered</span></td></tr>" +
            "</tbody></table>",

        "InventoryReport" or "StockReport" =>
            "<table><thead><tr><th>Item</th><th>SKU</th><th>On Hand</th><th>Reorder Point</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Widget Alpha</td><td>WGT-001</td><td>324</td><td>50</td></tr>" +
            "<tr><td>Gadget Beta</td><td>GDG-002</td><td>12</td><td><span class=\"badge amber\">40 &#9888;</span></td></tr>" +
            "<tr><td>Component Gamma</td><td>CMP-003</td><td>890</td><td>100</td></tr>" +
            "</tbody></table>",

        "FinanceReport" =>
            "<table><thead><tr><th>Category</th><th>Budget</th><th>Actual</th><th>Variance</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Revenue</td><td>&#8377; 50,00,000</td><td>&#8377; 48,20,000</td><td><span class=\"badge amber\">-3.6%</span></td></tr>" +
            "<tr><td>COGS</td><td>&#8377; 20,00,000</td><td>&#8377; 19,10,000</td><td><span class=\"badge green\">+4.5%</span></td></tr>" +
            "<tr><td>Operating Expenses</td><td>&#8377; 12,00,000</td><td>&#8377; 12,80,000</td><td><span class=\"badge amber\">-6.7%</span></td></tr>" +
            "</tbody></table>",

        "HRReport" =>
            "<table><thead><tr><th>Department</th><th>Headcount</th><th>Open Positions</th><th>Attrition</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Engineering</td><td>42</td><td>3</td><td>2.4%</td></tr>" +
            "<tr><td>Sales</td><td>18</td><td>1</td><td>5.6%</td></tr>" +
            "<tr><td>Operations</td><td>31</td><td>0</td><td>1.2%</td></tr>" +
            "</tbody></table>",

        "PayrollReport" =>
            "<table><thead><tr><th>Department</th><th>Employees</th><th>Gross Pay</th><th>Net Pay</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Engineering</td><td>42</td><td>&#8377; 42,00,000</td><td>&#8377; 36,80,000</td></tr>" +
            "<tr><td>Sales</td><td>18</td><td>&#8377; 16,20,000</td><td>&#8377; 14,10,000</td></tr>" +
            "<tr><td>Operations</td><td>31</td><td>&#8377; 24,80,000</td><td>&#8377; 21,60,000</td></tr>" +
            "</tbody></table>",

        "SubscriptionReport" =>
            "<table><thead><tr><th>Plan</th><th>Subscribers</th><th>MRR</th><th>Churn</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>Starter</td><td>128</td><td>&#8377; 1,28,000</td><td>2.3%</td></tr>" +
            "<tr><td>Pro</td><td>64</td><td>&#8377; 3,20,000</td><td>1.1%</td></tr>" +
            "<tr><td>Enterprise</td><td>12</td><td>&#8377; 2,40,000</td><td>0%</td></tr>" +
            "</tbody></table>",

        "ProjectReport" =>
            "<table><thead><tr><th>Project</th><th>Owner</th><th>Progress</th><th>Status</th></tr></thead>" +
            "<tbody>" +
            "<tr><td>ERP Migration</td><td>Priya S.</td><td>72%</td><td><span class=\"badge green\">On Track</span></td></tr>" +
            "<tr><td>Portal Redesign</td><td>Ravi M.</td><td>45%</td><td><span class=\"badge amber\">At Risk</span></td></tr>" +
            "<tr><td>Infra Upgrade</td><td>Anjali K.</td><td>90%</td><td><span class=\"badge blue\">Finishing</span></td></tr>" +
            "</tbody></table>",

        _ => "<p style=\"color:#64748b;font-size:13px\">This custom report will include data specific to your configuration.</p>"
    };
}
