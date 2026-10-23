using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class DeliveryNoteDocument : IDocument
{
    private readonly DeliveryNotePdfModel _m;

    public DeliveryNoteDocument(DeliveryNotePdfModel model) => _m = model;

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
                        c.Item().Text("Delivery Note").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text(_m.DeliveryNumber).FontSize(14).Bold();
                        c.Item().Text(_m.ScheduledDate.ToString("dd MMM yyyy")).FontColor(Colors.Grey.Darken1);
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
                        c.Item().Text("Ship To").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.CustomerName).FontSize(12);
                        if (!string.IsNullOrWhiteSpace(_m.DeliveryAddress))
                        {
                            foreach (var line in _m.DeliveryAddress.Split('\n'))
                                c.Item().Text(line).FontColor(Colors.Grey.Darken1);
                        }
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text("Sales Order").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_m.SoNumber);
                        if (!string.IsNullOrWhiteSpace(_m.TrackingNumber))
                        {
                            c.Item().PaddingTop(6).Text("Tracking").SemiBold().FontColor(Colors.Grey.Darken1);
                            c.Item().Text(_m.TrackingNumber);
                        }
                    });
                });

                if (!string.IsNullOrWhiteSpace(_m.Notes))
                    col.Item().Background(Colors.Grey.Lighten4).Padding(8).Text(_m.Notes).FontColor(Colors.Grey.Darken2);

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(6);
                        columns.RelativeColumn(1);
                    });

                    table.Header(header =>
                    {
                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingBottom(4).Text("Item").SemiBold();
                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingBottom(4).AlignCenter().Text("Qty").SemiBold();
                    });

                    foreach (var line in _m.Lines)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(line.ProductName);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignCenter().Text(line.Qty.ToString());
                    }
                });

                col.Item().AlignRight().Column(c =>
                {
                    c.Item().Text($"Total items: {_m.Lines.Count}").SemiBold();
                });
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("Delivery Note · ").FontColor(Colors.Grey.Darken1);
                t.Span(_m.DeliveryNumber).SemiBold();
                t.Span(" · Page ").FontColor(Colors.Grey.Darken1);
                t.CurrentPageNumber();
                t.Span(" of ").FontColor(Colors.Grey.Darken1);
                t.TotalPages();
            });
        });
    }
}
