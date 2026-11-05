using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class Form16Document : IDocument
{
    private readonly Form16PdfModel _model;

    public Form16Document(Form16PdfModel model)
    {
        _model = model;
    }

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Column(col =>
            {
                col.Item().Text(_model.OrganisationName).FontSize(16).Bold();
                col.Item().Text($"Form 16 — {_model.FinancialYearDisplay}").FontSize(12).FontColor(Colors.Grey.Darken1);
                col.Item().PaddingTop(6).Background(Colors.Amber.Lighten4).Padding(6)
                    .Text("Structurally correct, not government-portal validated. A CA/compliance review is required before filing.")
                    .FontSize(8).FontColor(Colors.Amber.Darken3);
            });

            page.Content().PaddingVertical(14).Column(col =>
            {
                col.Spacing(14);

                col.Item().Text("Part A — Deductor and Deductee Details").FontSize(12).Bold();
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Deductor").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_model.OrganisationName);
                        c.Item().Text($"TAN: {_model.OrganisationTan ?? "Not available"}");
                        c.Item().Text($"PAN: {_model.OrganisationPan ?? "Not available"}");
                        if (!string.IsNullOrWhiteSpace(_model.OrganisationRegisteredAddress))
                            c.Item().Text(_model.OrganisationRegisteredAddress).FontColor(Colors.Grey.Darken1);
                    });

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Deductee").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_model.EmployeeName);
                        c.Item().Text($"PAN: {_model.EmployeePan ?? "Not available"}");
                        if (!string.IsNullOrWhiteSpace(_model.DesignationName))
                            c.Item().Text(_model.DesignationName);
                        c.Item().Text(_model.EmployeeEmail).FontColor(Colors.Grey.Darken1);
                    });
                });

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Quarter").SemiBold();
                        header.Cell().AlignRight().Text("Tax deducted (INR)").SemiBold();
                        header.Cell().ColumnSpan(2).PaddingTop(2).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    foreach (var (quarter, taxDeducted) in _model.QuarterlyTds)
                    {
                        table.Cell().Text($"Q{quarter}");
                        table.Cell().AlignRight().Text($"{taxDeducted:N2}");
                    }

                    if (_model.PriorEmployerIncome > 0)
                    {
                        table.Cell().Text("Tax deducted by previous employer(s)");
                        table.Cell().AlignRight().Text($"{_model.PriorEmployerTaxDeducted:N2}");
                    }

                    table.Cell().PaddingTop(4).Text("Total tax deposited").Bold();
                    table.Cell().PaddingTop(4).AlignRight().Text($"{_model.TotalTaxDeposited:N2}").Bold();
                });

                col.Item().Text("Part B — Salary and Tax Computation").FontSize(12).Bold();

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Earnings").SemiBold();
                        header.Cell().AlignRight().Text("Amount (INR)").SemiBold();
                        header.Cell().ColumnSpan(2).PaddingTop(2).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    table.Cell().Text("Basic");
                    table.Cell().AlignRight().Text($"{_model.AnnualBasic:N2}");
                    table.Cell().Text("HRA");
                    table.Cell().AlignRight().Text($"{_model.AnnualHra:N2}");
                    table.Cell().Text("Special allowance");
                    table.Cell().AlignRight().Text($"{_model.AnnualSpecialAllowance:N2}");
                    table.Cell().Text("Bonus");
                    table.Cell().AlignRight().Text($"{_model.AnnualBonusAmount:N2}");
                    table.Cell().PaddingTop(4).Text("Gross salary (this employer)").Bold();
                    table.Cell().PaddingTop(4).AlignRight().Text($"{_model.GrossSalary:N2}").Bold();

                    if (_model.PriorEmployerIncome > 0)
                    {
                        table.Cell().PaddingTop(2).Text("Income from previous employer(s)");
                        table.Cell().PaddingTop(2).AlignRight().Text($"{_model.PriorEmployerIncome:N2}");
                    }
                });

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text($"Deductions ({_model.Regime} regime)").SemiBold();
                        header.Cell().AlignRight().Text("Amount (INR)").SemiBold();
                        header.Cell().ColumnSpan(2).PaddingTop(2).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    table.Cell().Text("Standard deduction");
                    table.Cell().AlignRight().Text($"{_model.StandardDeduction:N2}");
                    table.Cell().Text("HRA exemption");
                    table.Cell().AlignRight().Text($"{_model.HraExemption:N2}");
                    table.Cell().Text("Section 80C");
                    table.Cell().AlignRight().Text($"{_model.Section80CAmount:N2}");
                    table.Cell().Text("Section 80D");
                    table.Cell().AlignRight().Text($"{_model.Section80DAmount:N2}");
                    if (_model.Section80CCD2Amount > 0)
                    {
                        table.Cell().Text("Section 80CCD(2) — Employer NPS");
                        table.Cell().AlignRight().Text($"{_model.Section80CCD2Amount:N2}");
                    }
                });

                if (_model.Surcharge > 0)
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Surcharge (on tax, after marginal relief)");
                        row.RelativeItem().AlignRight().Text($"INR {_model.Surcharge:N2}");
                    });
                }

                col.Item().PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Darken1).PaddingTop(6)
                    .Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Taxable income").FontSize(11);
                            c.Item().Text($"INR {_model.TaxableIncome:N2}").FontSize(13).Bold();
                        });
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignRight().Text("Total tax liability").FontSize(11);
                            c.Item().AlignRight().Text($"INR {_model.TotalTaxLiability:N2}").FontSize(13).Bold();
                        });
                    });
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("This is a system-generated Form 16 and does not require a signature.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
