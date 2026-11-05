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

                // Salary breakdown — always shown. Use stored per-component values when
                // available; for older offers that pre-date per-component tracking, derive a
                // standard 40/20/40 (Basic/HRA/Special) split from the total annual CTC.
                var hasStoredComponents = _model.BasicMonthly.HasValue || _model.HraMonthly.HasValue
                    || _model.SpecialAllowanceMonthly.HasValue;

                var monthlyCtc = _model.OfferedCtc / 12;
                var basicMonthly = _model.BasicMonthly ?? Math.Round(monthlyCtc * 0.40m, 2);
                var hraMonthly = _model.HraMonthly ?? Math.Round(monthlyCtc * 0.20m, 2);
                var specialMonthly = _model.SpecialAllowanceMonthly ?? Math.Round(monthlyCtc * 0.40m, 2);

                col.Item().PaddingTop(10).Column(heading =>
                {
                    heading.Item().Text("Compensation Breakdown").SemiBold().FontSize(12);
                    if (!hasStoredComponents)
                        heading.Item().Text("(Indicative — based on standard 40/20/40 structure)")
                            .FontSize(9).FontColor(Colors.Grey.Medium);
                });

                col.Item().Border(1).BorderColor(Colors.Grey.Lighten1).Column(table =>
                {
                    // Header row
                    table.Item().Background(Colors.Grey.Lighten3).Padding(6).Row(hdr =>
                    {
                        hdr.RelativeItem(3).Text("Component").SemiBold().FontSize(10);
                        hdr.RelativeItem(2).AlignRight().Text("Monthly (INR)").SemiBold().FontSize(10);
                        hdr.RelativeItem(2).AlignRight().Text("Annual (INR)").SemiBold().FontSize(10);
                    });

                    void CompRow(string label, decimal? monthly)
                    {
                        if (!monthly.HasValue || monthly.Value == 0) return;
                        table.Item().BorderTop(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Row(r =>
                        {
                            r.RelativeItem(3).Text(label).FontSize(10);
                            r.RelativeItem(2).AlignRight().Text($"{monthly.Value:N2}").FontSize(10);
                            r.RelativeItem(2).AlignRight().Text($"{monthly.Value * 12:N2}").FontSize(10);
                        });
                    }

                    CompRow("Basic", basicMonthly);
                    CompRow("House Rent Allowance (HRA)", hraMonthly);
                    CompRow("Special Allowance", specialMonthly);
                    CompRow("Leave Travel Allowance (LTA)", _model.LtaMonthly);
                    CompRow("Mobile Allowance", _model.MobileMonthly);
                    CompRow("Petrol Allowance", _model.PetrolMonthly);
                    CompRow("Driver Allowance", _model.DriverMonthly);
                    CompRow("Professional Improvement", _model.ProfessionalImprovementMonthly);
                    CompRow("Internet Allowance", _model.InternetMonthly);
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
