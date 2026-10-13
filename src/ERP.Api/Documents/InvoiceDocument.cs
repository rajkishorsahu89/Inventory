using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class InvoiceDocument : IDocument
{
    private readonly InvoicePdfModel _m;

    public InvoiceDocument(InvoicePdfModel model) => _m = model;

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
                        c.Item().Text("Tax Invoice").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text(_m.InvoiceNumber).FontSize(14).Bold();
                        c.Item().Text(_m.InvoiceDate.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
                        if (_m.DueDate.HasValue)
                            c.Item().Text($"Due: {_m.DueDate.Value:dd MMM yyyy}").FontColor(Colors.Grey.Darken1);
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
                        c.Item().Text("Bill To").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.CustomerName).FontSize(12);
                        if (!string.IsNullOrWhiteSpace(_m.CustomerEmail))
                            c.Item().Text(_m.CustomerEmail).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text("Sales Order").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.SoNumber);
                        c.Item().PaddingTop(4).Text("Status").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.Status);
                    });
                });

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
                    table.Cell().ColumnSpan(3).PaddingTop(6).AlignRight().Text("Subtotal").SemiBold();
                    table.Cell().PaddingTop(6).AlignRight().Text($"₹{_m.TotalAmount:N2}").SemiBold();
                });

                col.Item().AlignRight().Column(c =>
                {
                    c.Item().Text($"Total: ₹{_m.TotalAmount:N2}").FontSize(13).Bold();
                    if (_m.AmountPaid > 0)
                    {
                        c.Item().Text($"Received: ₹{_m.AmountPaid:N2}").FontColor(Colors.Green.Darken1);
                        c.Item().Text($"Balance due: ₹{(_m.TotalAmount - _m.AmountPaid):N2}").FontColor(Colors.Red.Darken1).Bold();
                    }
                });
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("This is a system-generated invoice.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
