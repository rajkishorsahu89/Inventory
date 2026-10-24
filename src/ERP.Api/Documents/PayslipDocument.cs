using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class PayslipDocument : IDocument
{
    private readonly PayslipPdfModel _model;

    public PayslipDocument(PayslipPdfModel model)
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
                col.Item().Text(
                    _model.RunType == "OffCycle"
                        ? $"Payslip — {_model.MonthName} {_model.PayPeriodYear} (Off-cycle)"
                        : $"Payslip — {_model.MonthName} {_model.PayPeriodYear}")
                    .FontSize(12).FontColor(Colors.Grey.Darken1);

                if (_model.RunStatus == "Reversed")
                {
                    col.Item().PaddingTop(4).Background(Colors.Red.Lighten4).Padding(6)
                        .Text("This payroll run was reversed after issue — treat these figures as superseded.")
                        .FontColor(Colors.Red.Darken2).Bold();
                }
            });

            page.Content().PaddingVertical(14).Column(col =>
            {
                col.Spacing(14);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Employee").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(_model.EmployeeName).FontSize(12);
                        if (!string.IsNullOrWhiteSpace(_model.DesignationName))
                            c.Item().Text(_model.DesignationName);
                        c.Item().Text(_model.EmployeeEmail).FontColor(Colors.Grey.Darken1);
                    });

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Pay period").SemiBold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text($"{_model.MonthName} {_model.PayPeriodYear}").FontSize(12);
                        c.Item().Text($"Run date: {_model.RunDate:d MMM yyyy}").FontColor(Colors.Grey.Darken1);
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
                        header.Cell().Text("Earnings").SemiBold();
                        header.Cell().AlignRight().Text("Amount (INR)").SemiBold();
                        header.Cell().ColumnSpan(2).PaddingTop(2).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    table.Cell().Text("Basic");
                    table.Cell().AlignRight().Text($"{_model.Basic:N2}");
                    table.Cell().Text("HRA");
                    table.Cell().AlignRight().Text($"{_model.Hra:N2}");
                    table.Cell().Text("Special allowance");
                    table.Cell().AlignRight().Text($"{_model.SpecialAllowance:N2}");
                    table.Cell().Text("Bonus");
                    table.Cell().AlignRight().Text($"{_model.BonusAmount:N2}");
                    table.Cell().PaddingTop(4).Text("Total earnings").Bold();
                    table.Cell().PaddingTop(4).AlignRight().Text($"{(_model.GrossPay + _model.BonusAmount):N2}").Bold();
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
                        header.Cell().Text("Deductions").SemiBold();
                        header.Cell().AlignRight().Text("Amount (INR)").SemiBold();
                        header.Cell().ColumnSpan(2).PaddingTop(2).BorderBottom(1).BorderColor(Colors.Grey.Lighten1);
                    });

                    table.Cell().Text("PF (employee contribution)");
                    table.Cell().AlignRight().Text($"{_model.PfEmployeeContribution:N2}");
                    table.Cell().Text("ESI (employee contribution)");
                    table.Cell().AlignRight().Text($"{_model.EsiEmployeeDeduction:N2}");
                    table.Cell().Text("Tax deducted");
                    table.Cell().AlignRight().Text($"{_model.TaxDeducted:N2}");
                    table.Cell().Text("Professional tax");
                    table.Cell().AlignRight().Text($"{_model.ProfessionalTaxDeducted:N2}");
                    table.Cell().Text("Loan EMI");
                    table.Cell().AlignRight().Text($"{_model.LoanDeduction:N2}");
                    if (_model.LopDeduction > 0)
                    {
                        table.Cell().Text($"Loss of Pay ({_model.LopDays} day{(_model.LopDays == 1 ? "" : "s")})");
                        table.Cell().AlignRight().Text($"{_model.LopDeduction:N2}");
                    }
                });

                if (_model.ReimbursementAmount > 0)
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Reimbursement (non-taxable)").FontColor(Colors.Grey.Darken1);
                        row.RelativeItem().AlignRight().Text($"+ INR {_model.ReimbursementAmount:N2}").FontColor(Colors.Grey.Darken1);
                    });
                }

                if (_model.GratuityAmount > 0)
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Gratuity (non-taxable)").FontColor(Colors.Grey.Darken1);
                        row.RelativeItem().AlignRight().Text($"+ INR {_model.GratuityAmount:N2}").FontColor(Colors.Grey.Darken1);
                    });
                }

                if (_model.LeaveEncashmentAmount > 0)
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Leave encashment (non-taxable)").FontColor(Colors.Grey.Darken1);
                        row.RelativeItem().AlignRight().Text($"+ INR {_model.LeaveEncashmentAmount:N2}").FontColor(Colors.Grey.Darken1);
                    });
                }

                col.Item().PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Darken1).PaddingTop(6)
                    .Row(row =>
                    {
                        row.RelativeItem().Text("Net pay").FontSize(13).Bold();
                        row.RelativeItem().AlignRight().Text($"INR {_model.NetPay:N2}").FontSize(13).Bold();
                    });

                col.Item().PaddingTop(10).Text("Employer contributions (not deducted from pay)").FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text($"PF (employer contribution): INR {_model.PfEmployerContribution:N2}").FontSize(9).FontColor(Colors.Grey.Darken1);
                    row.RelativeItem().Text($"Pension contribution: INR {_model.PensionContribution:N2}").FontSize(9).FontColor(Colors.Grey.Darken1);
                });
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text($"ESI (employer contribution): INR {_model.EsiEmployerContribution:N2}").FontSize(9).FontColor(Colors.Grey.Darken1);
                });
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("This is a system-generated payslip and does not require a signature.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });
    }
}
