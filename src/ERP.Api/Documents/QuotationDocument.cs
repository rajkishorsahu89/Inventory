using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class QuotationDocument : IDocument
{
    private readonly QuotationPdfModel _m;

    public QuotationDocument(QuotationPdfModel model) => _m = model;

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
                        c.Item().Text("Sales Quotation").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text(_m.QuoteNumber).FontSize(14).Bold();
                        c.Item().Text(_m.QuoteDate.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
                        if (_m.ExpiryDate.HasValue)
                            c.Item().Text($"Valid until: {_m.ExpiryDate.Value:dd MMM yyyy}").FontColor(Colors.Orange.Darken2);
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
                        c.Item().Text("Prepared For").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.CustomerName).FontSize(12);
                        if (!string.IsNullOrWhiteSpace(_m.CustomerEmail))
                            c.Item().Text(_m.CustomerEmail).FontColor(Colors.Grey.Darken1);
                        if (!string.IsNullOrWhiteSpace(_m.CustomerPhone))
                            c.Item().Text(_m.CustomerPhone).FontColor(Colors.Grey.Darken1);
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
                        header.Cell().AlignRight().Text("Amount").SemiBold();
                        header.Cell().ColumnSpan(4).PaddingTop(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    foreach (var line in _m.Lines)
                    {
                        table.Cell().PaddingVertical(3).Text(line.ProductName);
                        table.Cell().PaddingVertical(3).AlignCenter().Text(line.Qty.ToString());
                        table.Cell().PaddingVertical(3).AlignRight().Text($"₹{line.UnitPrice:N2}");
                        table.Cell().PaddingVertical(3).AlignRight().Text($"₹{line.LineTotal:N2}");
                    }

                    table.Cell().ColumnSpan(4).PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Lighten1);
                    table.Cell().ColumnSpan(3).PaddingTop(6).AlignRight().Text("Total").SemiBold();
                    table.Cell().PaddingTop(6).AlignRight().Text($"₹{_m.TotalAmount:N2}").SemiBold();
                });
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("This quotation is subject to acceptance within the validity period.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
