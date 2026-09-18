using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

// A formal letter, not a data table — deliberately plainer than PayslipDocument's
// earnings/deductions breakdown, since an offer letter is prose with a few
// highlighted facts, not a statement.
public class OfferLetterDocument : IDocument
{
    private readonly OfferLetterPdfModel _model;

    public OfferLetterDocument(OfferLetterPdfModel model)
    {
        _model = model;
    }

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(48);
            page.DefaultTextStyle(x => x.FontSize(11));

            page.Header().Column(col =>
            {
                col.Item().Text(_model.OrganisationName).FontSize(18).Bold();
                col.Item().Text("Offer of Employment").FontSize(12).FontColor(Colors.Grey.Darken1);
            });

            page.Content().PaddingVertical(20).Column(col =>
            {
                col.Spacing(12);

                col.Item().Text($"{_model.ExtendedAt:d MMMM yyyy}").FontColor(Colors.Grey.Darken1);

                col.Item().PaddingTop(6).Text($"Dear {_model.CandidateName},");

                col.Item().Text(
                    $"We are pleased to offer you the position of {_model.JobPostingTitle} at {_model.OrganisationName}. " +
                    "We were impressed by your background and are excited about the possibility of you joining our team.")
                    .LineHeight(1.4f);

                col.Item().PaddingTop(6).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(12).Column(details =>
                {
                    details.Spacing(6);

                    details.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Position").SemiBold();
                        row.RelativeItem().AlignRight().Text(_model.JobPostingTitle);
                    });
                    details.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Annual CTC").SemiBold();
                        row.RelativeItem().AlignRight().Text($"INR {_model.OfferedCtc:N2}");
                    });
                    if (_model.ProposedStartDate is { } startDate)
                    {
                        details.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Proposed start date").SemiBold();
                            row.RelativeItem().AlignRight().Text($"{startDate:d MMMM yyyy}");
                        });
                    }
                });

                if (!string.IsNullOrWhiteSpace(_model.Notes))
                    col.Item().Text(_model.Notes).FontColor(Colors.Grey.Darken1);

                col.Item().PaddingTop(6).Text(
                    "This offer is contingent on the details discussed during the interview process. " +
                    "Please log in to your candidate portal to accept or decline this offer.")
                    .LineHeight(1.4f);

                col.Item().PaddingTop(10).Text("We look forward to welcoming you to the team.");

                col.Item().PaddingTop(16).Text($"Sincerely,\n{_model.OrganisationName}").LineHeight(1.4f);
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("This is a system-generated offer letter.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
