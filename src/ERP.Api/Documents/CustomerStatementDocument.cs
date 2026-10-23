using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class CustomerStatementDocument : IDocument
{
    private readonly CustomerStatementPdfModel _m;

    public CustomerStatementDocument(CustomerStatementPdfModel model) => _m = model;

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
                        c.Item().Text("Customer Statement").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text(_m.CustomerName).FontSize(14).Bold();
                        c.Item().Text($"As of {_m.GeneratedAt:dd MMM yyyy}").FontColor(Colors.Grey.Darken1);
                    });
                });
                col.Item().PaddingTop(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingVertical(16).Column(col =>
            {
                col.Spacing(16);

                // Summary row
                col.Item().Background(Colors.Grey.Lighten4).Padding(12).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Total Invoiced").FontColor(Colors.Grey.Darken1);
                        c.Item().Text($"{_m.TotalInvoiced:N2}").FontSize(13).SemiBold();
                    });
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Total Paid").FontColor(Colors.Grey.Darken1);
                        c.Item().Text($"{_m.TotalPaid:N2}").FontSize(13).SemiBold().FontColor(Colors.Green.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text("Outstanding Balance").FontColor(Colors.Grey.Darken1);
                        c.Item().Text($"{_m.TotalOutstanding:N2}").FontSize(13).SemiBold()
                            .FontColor(_m.TotalOutstanding > 0 ? Colors.Red.Darken1 : Colors.Green.Darken1);
                    });
                });

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1);
                    });

                    void HeaderCell(string text) =>
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingBottom(4).Text(text).SemiBold();

                    HeaderCell("Invoice #"); HeaderCell("Date"); HeaderCell("Due Date");
                    HeaderCell("Amount"); HeaderCell("Paid"); HeaderCell("Balance"); HeaderCell("Status");

                    foreach (var l in _m.Lines)
                    {
                        void DataCell(string text, bool right = false, bool bold = false)
                        {
                            var cell = table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                            var t = right ? cell.AlignRight().Text(text) : cell.Text(text);
                            if (bold) t.SemiBold();
                        }

                        DataCell(l.InvoiceNumber);
                        DataCell(l.InvoiceDate.ToString("dd MMM yyyy"));
                        DataCell(l.DueDate.HasValue ? l.DueDate.Value.ToString("dd MMM yyyy") : "—");
                        DataCell(l.TotalAmount.ToString("N2"), right: true);
                        DataCell(l.AmountPaid.ToString("N2"), right: true);
                        DataCell(l.Balance.ToString("N2"), right: true, bold: l.Balance > 0);
                        DataCell(l.Status);
                    }
                });
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("Statement for ").FontColor(Colors.Grey.Darken1);
                t.Span(_m.CustomerName).SemiBold();
                t.Span(" · Page ").FontColor(Colors.Grey.Darken1);
                t.CurrentPageNumber();
                t.Span(" of ").FontColor(Colors.Grey.Darken1);
                t.TotalPages();
            });
        });
    }
}
