using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public record DepreciationScheduleRow(
    int PeriodYear, int PeriodMonth, decimal Amount, decimal ClosingValue, string? Notes, DateTime RecordedAt);

public record DepreciationSchedulePdfModel(
    string OrganisationName,
    string AssetCode,
    string AssetName,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    decimal CurrentValue,
    string DepreciationMethod,
    int UsefulLifeYears,
    DateTime GeneratedAt,
    IReadOnlyList<DepreciationScheduleRow> Rows);

public class DepreciationScheduleDocument : IDocument
{
    private static readonly string[] MonthNames = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private readonly DepreciationSchedulePdfModel _m;

    public DepreciationScheduleDocument(DepreciationSchedulePdfModel model) => _m = model;

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(x => x.FontSize(9));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_m.OrganisationName).FontSize(16).Bold();
                        c.Item().Text("Depreciation Schedule").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text($"Generated: {_m.GeneratedAt:dd MMM yyyy}").FontColor(Colors.Grey.Darken1);
                    });
                });
                col.Item().PaddingTop(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingVertical(12).Column(col =>
            {
                // Asset summary box
                col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(info =>
                {
                    info.Item().Row(r =>
                    {
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"Asset Code: {_m.AssetCode}").SemiBold();
                            c.Item().Text(_m.AssetName).FontSize(12).Bold();
                            c.Item().Text(_m.Category ?? "Uncategorized").FontColor(Colors.Grey.Darken1);
                        });
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"Purchase Date: {_m.PurchaseDate:dd MMM yyyy}").FontColor(Colors.Grey.Darken1);
                            c.Item().Text($"Purchase Cost: ₹{_m.PurchaseCost:N0}").SemiBold();
                            c.Item().Text($"Current Value: ₹{_m.CurrentValue:N0}").SemiBold();
                        });
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"Method: {_m.DepreciationMethod}").FontColor(Colors.Grey.Darken1);
                            c.Item().Text($"Useful Life: {_m.UsefulLifeYears} yr").FontColor(Colors.Grey.Darken1);
                            var totalDep = _m.Rows.Sum(r => r.Amount);
                            c.Item().Text($"Total Depreciated: ₹{totalDep:N0}").SemiBold();
                        });
                    });
                });

                col.Item().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.5f); // Period
                        columns.RelativeColumn(2);    // Amount
                        columns.RelativeColumn(2);    // Closing value
                        columns.RelativeColumn(3);    // Notes
                        columns.RelativeColumn(2);    // Recorded
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Period").SemiBold();
                        header.Cell().AlignRight().Text("Depreciation").SemiBold();
                        header.Cell().AlignRight().Text("Closing Value").SemiBold();
                        header.Cell().Text("Notes").SemiBold();
                        header.Cell().AlignRight().Text("Recorded").SemiBold();
                        header.Cell().ColumnSpan(5).PaddingTop(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    });

                    if (_m.Rows.Count == 0)
                    {
                        table.Cell().ColumnSpan(5).PaddingVertical(12).AlignCenter()
                            .Text("No depreciation records yet.").FontColor(Colors.Grey.Medium);
                    }
                    else
                    {
                        var alternate = false;
                        foreach (var r in _m.Rows.OrderBy(r => r.PeriodYear).ThenBy(r => r.PeriodMonth))
                        {
                            alternate = !alternate;
                            var bg = alternate ? Colors.Grey.Lighten5 : Colors.White;
                            var monthName = r.PeriodMonth >= 1 && r.PeriodMonth <= 12 ? MonthNames[r.PeriodMonth - 1] : r.PeriodMonth.ToString();
                            table.Cell().Background(bg).PaddingVertical(4).Text($"{monthName} {r.PeriodYear}");
                            table.Cell().Background(bg).PaddingVertical(4).AlignRight().Text($"₹{r.Amount:N2}");
                            table.Cell().Background(bg).PaddingVertical(4).AlignRight().Text($"₹{r.ClosingValue:N2}").SemiBold();
                            table.Cell().Background(bg).PaddingVertical(4).Text(r.Notes ?? "—").FontColor(Colors.Grey.Darken1);
                            table.Cell().Background(bg).PaddingVertical(4).AlignRight().Text(r.RecordedAt.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
                        }

                        var total = _m.Rows.Sum(r => r.Amount);
                        table.Cell().ColumnSpan(5).PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Lighten2);
                        table.Cell().PaddingTop(6).Text("Total").SemiBold();
                        table.Cell().PaddingTop(6).AlignRight().Text($"₹{total:N2}").SemiBold();
                        table.Cell().ColumnSpan(3);
                    }
                });
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Confidential — For internal use only").FontSize(7).FontColor(Colors.Grey.Medium);
                text.Span("   |   Page ").FontSize(7).FontColor(Colors.Grey.Medium);
                text.CurrentPageNumber().FontSize(7).FontColor(Colors.Grey.Medium);
                text.Span(" of ").FontSize(7).FontColor(Colors.Grey.Medium);
                text.TotalPages().FontSize(7).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
