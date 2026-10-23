using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public record AssetRegisterRow(
    string AssetCode,
    string Name,
    string? Category,
    DateTime PurchaseDate,
    decimal PurchaseCost,
    decimal CurrentValue,
    int DepreciationPercent,
    string Status);

public record AssetRegisterPdfModel(
    string OrganisationName,
    DateTime GeneratedAt,
    IReadOnlyList<AssetRegisterRow> Rows);

public class AssetRegisterDocument : IDocument
{
    private readonly AssetRegisterPdfModel _m;

    public AssetRegisterDocument(AssetRegisterPdfModel model) => _m = model;

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(36);
            page.DefaultTextStyle(x => x.FontSize(9));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_m.OrganisationName).FontSize(16).Bold();
                        c.Item().Text("Asset Register").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text($"Generated: {_m.GeneratedAt:dd MMM yyyy}").FontColor(Colors.Grey.Darken1);
                        c.Item().Text($"{_m.Rows.Count} asset{(_m.Rows.Count == 1 ? "" : "s")}").FontColor(Colors.Grey.Darken1);
                    });
                });
                col.Item().PaddingTop(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingVertical(12).Column(col =>
            {
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.2f); // Code
                        columns.RelativeColumn(3);    // Name
                        columns.RelativeColumn(1.5f); // Category
                        columns.RelativeColumn(1.5f); // Purchase date
                        columns.RelativeColumn(1.8f); // Purchase cost
                        columns.RelativeColumn(1.8f); // Current value
                        columns.RelativeColumn(1);    // Dep %
                        columns.RelativeColumn(1.2f); // Status
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Code").SemiBold();
                        header.Cell().Text("Name").SemiBold();
                        header.Cell().Text("Category").SemiBold();
                        header.Cell().Text("Purchase Date").SemiBold();
                        header.Cell().AlignRight().Text("Cost").SemiBold();
                        header.Cell().AlignRight().Text("Current Value").SemiBold();
                        header.Cell().AlignRight().Text("Dep %").SemiBold();
                        header.Cell().Text("Status").SemiBold();
                        header.Cell().ColumnSpan(8).PaddingTop(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    });

                    var alternateRow = false;
                    foreach (var r in _m.Rows)
                    {
                        alternateRow = !alternateRow;
                        var bg = alternateRow ? Colors.Grey.Lighten5 : Colors.White;

                        table.Cell().Background(bg).PaddingVertical(4).Text(r.AssetCode).FontFamily(Fonts.Courier).FontSize(8);
                        table.Cell().Background(bg).PaddingVertical(4).Text(r.Name);
                        table.Cell().Background(bg).PaddingVertical(4).Text(r.Category ?? "—").FontColor(Colors.Grey.Darken1);
                        table.Cell().Background(bg).PaddingVertical(4).Text(r.PurchaseDate.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
                        table.Cell().Background(bg).PaddingVertical(4).AlignRight().Text($"₹{r.PurchaseCost:N0}");
                        table.Cell().Background(bg).PaddingVertical(4).AlignRight().Text($"₹{r.CurrentValue:N0}").SemiBold();
                        table.Cell().Background(bg).PaddingVertical(4).AlignRight().Text($"{r.DepreciationPercent}%").FontColor(
                            r.DepreciationPercent >= 80 ? Colors.Red.Darken2 :
                            r.DepreciationPercent >= 50 ? Colors.Orange.Darken2 :
                            Colors.Grey.Darken1);
                        table.Cell().Background(bg).PaddingVertical(4).Text(
                            r.Status == "UnderMaintenance" ? "Maintenance" : r.Status);
                    }

                    // Totals row
                    var totalCost = _m.Rows.Sum(r => r.PurchaseCost);
                    var totalValue = _m.Rows.Sum(r => r.CurrentValue);
                    table.Cell().ColumnSpan(8).PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Lighten2);
                    table.Cell().ColumnSpan(4).PaddingTop(6).AlignRight().Text("Totals").SemiBold();
                    table.Cell().PaddingTop(6).AlignRight().Text($"₹{totalCost:N0}").SemiBold();
                    table.Cell().PaddingTop(6).AlignRight().Text($"₹{totalValue:N0}").SemiBold();
                    table.Cell().ColumnSpan(2);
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
