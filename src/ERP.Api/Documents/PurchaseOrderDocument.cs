using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class PurchaseOrderDocument : IDocument
{
    private readonly PurchaseOrderPdfModel _m;

    public PurchaseOrderDocument(PurchaseOrderPdfModel model) => _m = model;

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_m.OrganisationName).FontSize(18).Bold();
                        c.Item().Text("Purchase Order").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text(_m.PoNumber).FontSize(14).Bold();
                        c.Item().Text(_m.OrderDate.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
                        if (_m.ExpectedDate.HasValue)
                            c.Item().Text($"Expected: {_m.ExpectedDate.Value:dd MMM yyyy}").FontColor(Colors.Grey.Darken1);
                    });
                });
                col.Item().PaddingTop(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingVertical(16).Column(col =>
            {
                col.Spacing(16);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Supplier").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.SupplierName).FontSize(12);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text("Status").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.Status);
                    });
                });

                if (!string.IsNullOrWhiteSpace(_m.Notes))
                    col.Item().Background(Colors.Grey.Lighten4).Padding(8).Text(_m.Notes).FontColor(Colors.Grey.Darken2);

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(5);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Item").SemiBold();
                        header.Cell().AlignCenter().Text("Qty").SemiBold();
                        header.Cell().AlignRight().Text("Unit Price").SemiBold();
                        header.Cell().AlignRight().Text("Total").SemiBold();
                        header.Cell().ColumnSpan(4).PaddingTop(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    foreach (var line in _m.Lines)
                    {
                        table.Cell().PaddingVertical(3).Text(line.ProductName);
                        table.Cell().PaddingVertical(3).AlignCenter().Text(line.OrderedQty.ToString());
                        table.Cell().PaddingVertical(3).AlignRight().Text($"₹{line.UnitPrice:N2}");
                        table.Cell().PaddingVertical(3).AlignRight().Text($"₹{line.LineTotal:N2}");
                    }

                    table.Cell().ColumnSpan(4).PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Lighten1);
                    table.Cell().ColumnSpan(3).PaddingTop(6).AlignRight().Text("Order Total").SemiBold();
                    table.Cell().PaddingTop(6).AlignRight().Text($"₹{_m.TotalAmount:N2}").SemiBold();
                });
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Please quote the PO number in all correspondence and shipments.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
