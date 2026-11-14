using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class QuotationDocument : IDocument
{
    private readonly QuotationPdfModel _m;

    private const string Accent       = "#1e40af";
    private const string HeaderBg     = "#f1f5f9";
    private const string TableHeadBg  = "#e2e8f0";
    private const string DividerColor = "#cbd5e1";

    public QuotationDocument(QuotationPdfModel model) => _m = model;

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    private string Sym => _m.Currency switch
    {
        "USD" => "$",  "EUR" => "€",  "GBP" => "£",
        "JPY" => "¥",  "CNY" => "¥",  "AED" => "د.إ",
        _     => "₹",
    };

    private string Fmt(decimal v) => $"{Sym}{v:N2}";

    public void Compose(IDocumentContainer container)
    {
        var hasTax = _m.Lines.Any(l => l.TaxRatePercent > 0);

        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginHorizontal(36);
            page.MarginTop(0);
            page.MarginBottom(28);
            page.DefaultTextStyle(x => x.FontFamily("Helvetica").FontSize(9).FontColor(Colors.Grey.Darken3));

            // ── HEADER BAND ──────────────────────────────────────────────────
            page.Header().Background(HeaderBg).Column(hdr =>
            {
                // Org identity — centred
                hdr.Item().PaddingTop(12).PaddingBottom(10).Column(c =>
                {
                    if (_m.LogoBytes is { Length: > 0 })
                    {
                        c.Item().AlignCenter().MaxHeight(32).MaxWidth(110).Image(_m.LogoBytes).FitHeight();
                        c.Item().Height(4);
                    }
                    c.Item().AlignCenter()
                        .Text(_m.OrganisationName).FontSize(13).Bold().FontColor(Colors.Grey.Darken3);

                    if (!string.IsNullOrWhiteSpace(_m.OrgAddress))
                        c.Item().PaddingTop(2).AlignCenter()
                            .Text(_m.OrgAddress).FontSize(7.5f).FontColor(Colors.Grey.Darken1);

                    var contact = string.Join("  ·  ",
                        new[] { _m.OrgPhone, _m.OrgEmail }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    if (!string.IsNullOrWhiteSpace(contact))
                        c.Item().AlignCenter()
                            .Text(contact).FontSize(7.5f).FontColor(Colors.Grey.Darken1);

                    if (!string.IsNullOrWhiteSpace(_m.OrgPan))
                        c.Item().AlignCenter()
                            .Text($"PAN: {_m.OrgPan}").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                });

                // Full-width divider
                hdr.Item().BorderTop(1).BorderColor(DividerColor).Height(0);

                // Quotation details row
                hdr.Item().PaddingVertical(8).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("SALES QUOTATION")
                            .FontSize(6.5f).Bold().FontColor(Colors.Grey.Medium).LetterSpacing(0.08f);
                        c.Item().Text(_m.QuoteNumber).FontSize(12).Bold().FontColor(Colors.Grey.Darken3);
                        c.Item().Text(_m.QuoteDate.ToString("dd MMM yyyy"))
                            .FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        if (_m.ExpiryDate.HasValue)
                            c.Item().Text($"Valid until: {_m.ExpiryDate.Value:dd MMM yyyy}")
                                .FontSize(7.5f).FontColor("#b45309");
                    });

                    string statusBg = _m.Status switch
                    {
                        "Accepted" or "Converted" => "#16a34a",
                        "Rejected"                => "#dc2626",
                        "Sent"                    => "#2563eb",
                        _                         => "#475569",
                    };
                    row.AutoItem().AlignBottom()
                        .Background(statusBg).Padding(4).PaddingHorizontal(12)
                        .Text(_m.Status).FontSize(8).Bold().FontColor(Colors.White);
                });
            });

            // ── CONTENT ──────────────────────────────────────────────────────
            page.Content().PaddingTop(20).PaddingBottom(8).Column(col =>
            {
                col.Spacing(16);

                // Bill To + Quote Details
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("BILL TO")
                            .FontSize(7).Bold().FontColor(Colors.Grey.Medium).LetterSpacing(0.08f);
                        c.Item().Height(4);
                        c.Item().Text(_m.CustomerName).FontSize(13).Bold();
                        if (!string.IsNullOrWhiteSpace(_m.CustomerEmail))
                            c.Item().Text(_m.CustomerEmail).FontColor(Colors.Grey.Darken1);
                        if (!string.IsNullOrWhiteSpace(_m.CustomerPhone))
                            c.Item().Text(_m.CustomerPhone).FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(1).Background(Colors.Grey.Lighten2);
                    row.ConstantItem(16);

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("QUOTATION DETAILS")
                            .FontSize(7).Bold().FontColor(Colors.Grey.Medium).LetterSpacing(0.08f);
                        c.Item().Height(4);
                        InfoRow(c, "Quote No",    _m.QuoteNumber);
                        InfoRow(c, "Quote Date",  _m.QuoteDate.ToString("dd MMM yyyy"));
                        if (_m.ExpiryDate.HasValue)
                            InfoRow(c, "Valid Until", _m.ExpiryDate.Value.ToString("dd MMM yyyy"));
                        InfoRow(c, "Currency",    _m.Currency);
                        InfoRow(c, "Status",      _m.Status);
                    });
                });

                // Notes
                if (!string.IsNullOrWhiteSpace(_m.Notes))
                    col.Item().Background("#f8fafc").BorderLeft(3).BorderColor(Accent)
                        .Padding(10).Text(_m.Notes).FontSize(9).FontColor(Colors.Grey.Darken2);

                // ── ITEMS TABLE ───────────────────────────────────────────────
                col.Item().Table(table =>
                {
                    if (hasTax)
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(22);
                            cols.RelativeColumn(5);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(2);
                        });
                    }
                    else
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(22);
                            cols.RelativeColumn(6);
                            cols.RelativeColumn(1);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(2);
                        });
                    }

                    table.Header(header =>
                    {
                        header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6)
                            .Text("#").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                        header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6)
                            .Text("Item Description").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                        header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6).AlignRight()
                            .Text("Qty").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                        header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6).AlignRight()
                            .Text("Unit Price").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                        if (hasTax)
                        {
                            header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6).AlignRight()
                                .Text("Taxable Amt").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                            header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6).AlignRight()
                                .Text("GST %").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                            header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6).AlignRight()
                                .Text("GST Amt").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                        }
                        header.Cell().Background(TableHeadBg).PaddingVertical(7).PaddingHorizontal(6).AlignRight()
                            .Text("Total").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                    });

                    var idx = 0;
                    foreach (var line in _m.Lines)
                    {
                        idx++;
                        string bg = idx % 2 == 0 ? "#f8fafc" : Colors.White;
                        var lineTotal = hasTax ? line.TotalWithTax : line.LineTotal;

                        table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6)
                            .Text(idx.ToString()).FontSize(9).FontColor(Colors.Grey.Medium);
                        table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6)
                            .Text(line.ProductName).FontSize(9);
                        table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6).AlignRight()
                            .Text(line.Qty.ToString()).FontSize(9);
                        table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6).AlignRight()
                            .Text(Fmt(line.UnitPrice)).FontSize(9);
                        if (hasTax)
                        {
                            table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6).AlignRight()
                                .Text(Fmt(line.TaxableAmount)).FontSize(9);
                            table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6).AlignRight()
                                .Text($"{line.TaxRatePercent:0.##}%").FontSize(9);
                            table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6).AlignRight()
                                .Text(Fmt(line.TaxAmount)).FontSize(9);
                        }
                        table.Cell().Background(bg).PaddingVertical(6).PaddingHorizontal(6).AlignRight()
                            .Text(Fmt(lineTotal)).FontSize(9).Bold();
                    }
                });

                // ── TOTALS ────────────────────────────────────────────────────
                col.Item().AlignRight().Width(230).Column(c =>
                {
                    c.Item().Height(6);
                    TotalRow(c, "Subtotal",    Fmt(_m.SubTotal));
                    if (_m.TotalTax > 0)
                        TotalRow(c, "GST",     Fmt(_m.TotalTax));
                    c.Item().BorderTop(1).BorderColor(Accent).Height(1);
                    c.Item().Height(4);
                    TotalRow(c, "Quote Total", Fmt(_m.GrandTotal), grand: true);
                });

                // Terms note
                col.Item().PaddingTop(8).BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(10)
                    .Text("This quotation is valid for the period stated above. Prices are subject to change after expiry.")
                    .FontSize(7.5f).FontColor(Colors.Grey.Medium).Italic();
            });

            // ── FOOTER ───────────────────────────────────────────────────────
            page.Footer().BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(8).Row(row =>
            {
                row.RelativeItem()
                    .Text("Thank you for your business enquiry.")
                    .FontSize(7.5f).FontColor(Colors.Grey.Medium);
                row.AutoItem().Text(text =>
                {
                    text.Span("Powered by ").FontSize(7.5f).FontColor(Colors.Grey.Medium);
                    text.Span("StackKit Labs | ERP Platform").FontSize(7.5f).Bold().FontColor(Colors.Grey.Darken1);
                });
            });
        });
    }

    private static void InfoRow(ColumnDescriptor c, string label, string value)
    {
        c.Item().PaddingBottom(2).Row(r =>
        {
            r.ConstantItem(72).Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
            r.RelativeItem().Text(value).FontSize(8).SemiBold();
        });
    }

    private static void TotalRow(ColumnDescriptor c, string label, string value, bool grand = false)
    {
        c.Item().PaddingVertical(3).Row(r =>
        {
            r.RelativeItem()
                .Text(label).FontSize(grand ? 11 : 9).SemiBold()
                .FontColor(grand ? Colors.Grey.Darken3 : Colors.Grey.Darken2);
            r.ConstantItem(100).AlignRight()
                .Text(value).FontSize(grand ? 11 : 9).Bold()
                .FontColor(grand ? Colors.Grey.Darken3 : Colors.Grey.Darken2);
        });
    }
}
