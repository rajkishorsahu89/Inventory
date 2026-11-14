using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class PayslipDocument : IDocument
{
    private readonly PayslipPdfModel _model;

    private const string BorderClr   = "#cbd5e1";
    private const string HeaderBg    = "#f1f5f9";
    private const string TableHeadBg = "#e2e8f0";
    private const string AltBg       = "#f8fafc";

    public PayslipDocument(PayslipPdfModel model) => _model = model;

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(25);
            page.DefaultTextStyle(x => x.FontSize(8.5f));

            page.Content().Border(1).BorderColor(BorderClr).Column(col =>
            {
                // ── Company header ─────────────────────────────────────────────
                col.Item().BorderBottom(1).BorderColor(BorderClr)
                    .Padding(10).Row(row =>
                    {
                        // Logo on the left — fixed 50pt wide; invisible spacer when no logo
                        if (_model.LogoBytes is { Length: > 0 })
                            row.ConstantItem(50).PaddingRight(8).Image(_model.LogoBytes).FitArea();
                        else
                            row.ConstantItem(50);

                        // Company name + address centred in the remaining space
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text(_model.OrganisationName).FontSize(14).Bold();
                            if (!string.IsNullOrWhiteSpace(_model.OrganisationAddress))
                                c.Item().AlignCenter().Text(_model.OrganisationAddress)
                                    .FontSize(8).FontColor("#6B7280");
                        });

                        // Matching right spacer keeps the text visually centred
                        row.ConstantItem(50);
                    });

                // ── Title bar ──────────────────────────────────────────────────
                var suffix = _model.RunType == "OffCycle" ? " (OFF-CYCLE)" : "";
                col.Item().BorderBottom(1).BorderColor(BorderClr)
                    .Background(HeaderBg).Padding(6).AlignCenter()
                    .Text($"PAYSLIP FOR THE MONTH OF {_model.MonthName.ToUpper()} {_model.PayPeriodYear}{suffix}")
                    .FontSize(10).Bold();

                if (_model.RunStatus == "Reversed")
                    col.Item().BorderBottom(1).BorderColor(BorderClr)
                        .Background("#FEE2E2").Padding(5).AlignCenter()
                        .Text("THIS PAYROLL RUN WAS REVERSED — FIGURES SUPERSEDED")
                        .FontSize(9).Bold().FontColor("#991B1B");

                // ── Employee details grid ──────────────────────────────────────
                col.Item().BorderBottom(1).BorderColor(BorderClr).Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(1.4f); c.RelativeColumn(2.6f);
                        c.RelativeColumn(1.4f); c.RelativeColumn(2.6f);
                        c.RelativeColumn(1.4f); c.RelativeColumn(2.6f);
                    });

                    void Lbl(string text) =>
                        t.Cell().Background(TableHeadBg)
                            .BorderBottom(0.5f).BorderColor(BorderClr)
                            .PaddingHorizontal(5).PaddingVertical(3)
                            .Text(text).FontSize(7.5f).FontColor("#6B7280");

                    void Val(string? text) =>
                        t.Cell()
                            .BorderBottom(0.5f).BorderColor(BorderClr)
                            .PaddingHorizontal(5).PaddingVertical(3)
                            .Text(text ?? "—");

                    Lbl("Emp Code");        Val(_model.EmployeeCode);
                    Lbl("Emp Name");        Val(_model.EmployeeName);
                    Lbl("Department");      Val(_model.DepartmentName);

                    Lbl("Designation");     Val(_model.DesignationName);
                    Lbl("Date of Joining"); Val(_model.DateOfJoining.ToString("dd-MM-yyyy"));
                    Lbl("Location");        Val(_model.BranchName);

                    Lbl("Date of Birth");   Val(_model.DateOfBirth?.ToString("dd-MM-yyyy"));
                    Lbl("Gender");          Val(_model.Gender);
                    Lbl("PAN");             Val(_model.Pan);

                    Lbl("Bank A/c No");     Val(_model.BankAccountNumber);
                    Lbl("Email");           Val(_model.EmployeeEmail);
                    Lbl("Run Date");        Val(_model.RunDate.ToString("dd MMM yyyy"));
                });

                // ── Regime type row ───────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(_model.TaxRegime))
                    col.Item().BorderBottom(1).BorderColor(BorderClr).Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(1.4f); c.RelativeColumn(6.6f); });
                        t.Cell().Background(TableHeadBg)
                            .PaddingHorizontal(5).PaddingVertical(3)
                            .Text("Regime Type").FontSize(7.5f).FontColor("#6B7280");
                        t.Cell()
                            .PaddingHorizontal(5).PaddingVertical(3)
                            .Text(_model.TaxRegime).FontSize(8.5f).Bold();
                    });

                // ── Earnings / Deductions ──────────────────────────────────────
                var earns = BuildEarnings();
                var dedus = BuildDeductions();
                decimal totalE = earns.Sum(r => r.Amt);
                decimal totalD = dedus.Sum(r => r.Amt);
                decimal totalEYtd = earns.Sum(r => r.Ytd);
                decimal totalDYtd = dedus.Sum(r => r.Ytd);
                int maxR = Math.Max(earns.Count, dedus.Count);

                col.Item().BorderBottom(1).BorderColor(BorderClr).Table(t =>
                {
                    // Earnings: label(3.5) | amount(1.8) | ytd(1.8)  | divider(0.5) | deductions label(3.5) | amount(1.8) | ytd(1.8)
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(3.5f);
                        c.RelativeColumn(1.8f);
                        c.RelativeColumn(1.8f);
                        c.ConstantColumn(1);
                        c.RelativeColumn(3.5f);
                        c.RelativeColumn(1.8f);
                        c.RelativeColumn(1.8f);
                    });

                    void EH(string text, bool right = false)
                    {
                        var cell = t.Cell().Background(HeaderBg).BorderBottom(1).BorderColor(BorderClr).Padding(4);
                        if (right) cell.AlignRight().Text(text).SemiBold().FontSize(7.5f);
                        else cell.Text(text).SemiBold().FontSize(7.5f);
                    }

                    // Header row
                    EH("Earnings"); EH("Amount", true); EH("YTD", true);
                    t.Cell().Background(BorderClr);
                    EH("Deductions"); EH("Amount", true); EH("YTD", true);

                    // Data rows
                    for (int i = 0; i < maxR; i++)
                    {
                        if (i < earns.Count)
                        {
                            t.Cell().PaddingHorizontal(4).PaddingVertical(2).Text(earns[i].Lbl);
                            t.Cell().PaddingHorizontal(4).PaddingVertical(2).AlignRight().Text($"{earns[i].Amt:N2}");
                            t.Cell().PaddingHorizontal(4).PaddingVertical(2).AlignRight()
                                .Text(earns[i].Ytd > 0 ? $"{earns[i].Ytd:N2}" : "").FontColor("#6B7280");
                        }
                        else { t.Cell(); t.Cell(); t.Cell(); }

                        t.Cell().Background(BorderClr);

                        if (i < dedus.Count)
                        {
                            t.Cell().PaddingHorizontal(4).PaddingVertical(2).Text(dedus[i].Lbl);
                            t.Cell().PaddingHorizontal(4).PaddingVertical(2).AlignRight().Text($"{dedus[i].Amt:N2}");
                            t.Cell().PaddingHorizontal(4).PaddingVertical(2).AlignRight()
                                .Text(dedus[i].Ytd > 0 ? $"{dedus[i].Ytd:N2}" : "").FontColor("#6B7280");
                        }
                        else { t.Cell(); t.Cell(); t.Cell(); }
                    }

                    // Totals row
                    t.Cell().Background(AltBg).BorderTop(1).BorderColor(BorderClr).Padding(4).Text("Total Earnings").Bold();
                    t.Cell().Background(AltBg).BorderTop(1).BorderColor(BorderClr).Padding(4).AlignRight().Text($"{totalE:N2}").Bold();
                    t.Cell().Background(AltBg).BorderTop(1).BorderColor(BorderClr).Padding(4).AlignRight()
                        .Text(totalEYtd > 0 ? $"{totalEYtd:N2}" : "").Bold().FontColor("#6B7280");
                    t.Cell().Background(BorderClr);
                    t.Cell().Background(AltBg).BorderTop(1).BorderColor(BorderClr).Padding(4).Text("Total Deductions").Bold();
                    t.Cell().Background(AltBg).BorderTop(1).BorderColor(BorderClr).Padding(4).AlignRight().Text($"{totalD:N2}").Bold();
                    t.Cell().Background(AltBg).BorderTop(1).BorderColor(BorderClr).Padding(4).AlignRight()
                        .Text(totalDYtd > 0 ? $"{totalDYtd:N2}" : "").Bold().FontColor("#6B7280");
                });

                // ── Net Pay ────────────────────────────────────────────────────
                col.Item().BorderBottom(1).BorderColor(BorderClr).Padding(7)
                    .Row(row =>
                    {
                        row.RelativeItem().Text("Net Pay").FontSize(11).Bold();
                        row.AutoItem().Text($"Rs. {_model.NetPay:N2}").FontSize(11).Bold();
                    });

                // ── In Words ───────────────────────────────────────────────────
                col.Item().BorderBottom(1).BorderColor(BorderClr).Padding(5)
                    .Row(row =>
                    {
                        row.AutoItem().PaddingRight(8).Text("In Words").SemiBold();
                        row.RelativeItem().Text(ToWords(_model.NetPay));
                    });

                // ── Employer contributions ─────────────────────────────────────
                col.Item().BorderBottom(1).BorderColor(BorderClr)
                    .Background(AltBg).Padding(5).Row(row =>
                    {
                        row.RelativeItem()
                            .Text($"PF (Employer): INR {_model.PfEmployerContribution:N2}")
                            .FontSize(7.5f).FontColor("#6B7280");
                        row.RelativeItem()
                            .Text($"Pension: INR {_model.PensionContribution:N2}")
                            .FontSize(7.5f).FontColor("#6B7280");
                        row.RelativeItem()
                            .Text($"ESI (Employer): INR {_model.EsiEmployerContribution:N2}")
                            .FontSize(7.5f).FontColor("#6B7280");
                    });

                // ── Days summary ───────────────────────────────────────────────
                int dim = DateTime.DaysInMonth(_model.PayPeriodYear, _model.PayPeriodMonth);
                decimal netDays = dim - _model.LopDays;

                col.Item().BorderBottom(1).BorderColor(BorderClr).Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn();
                        c.RelativeColumn(); c.RelativeColumn();
                    });

                    void DH(string text) =>
                        t.Cell().Background(HeaderBg)
                            .BorderBottom(0.5f).BorderColor(BorderClr)
                            .Padding(4).AlignCenter().Text(text).SemiBold().FontSize(7.5f);

                    void DV(string text) =>
                        t.Cell().Padding(4).AlignCenter().Text(text);

                    DH("Days In Month"); DH("Arrear Days");       DH("LOP Days");
                    DH("LOP Deduction (INR)");                    DH("Net Days Worked");

                    DV($"{dim}.0");
                    DV("0.0");
                    DV(_model.LopDays == 0 ? "0.0" : $"{_model.LopDays:F1}");
                    DV(_model.LopDeduction == 0 ? "0.00" : $"{_model.LopDeduction:N2}");
                    DV($"{netDays:F1}");
                });

                // ── Footer ─────────────────────────────────────────────────────
                col.Item().Padding(6).AlignCenter()
                    .Text("This is a system-generated payslip and does not require a signature.")
                    .FontSize(7.5f).FontColor(Colors.Grey.Medium);
            });
        });
    }

    private List<(string Lbl, decimal Amt, decimal Ytd)> BuildEarnings()
    {
        var list = new List<(string, decimal, decimal)>();
        bool hasBreakdown = _model.Basic > 0 || _model.Hra > 0 || _model.SpecialAllowance > 0;
        if (hasBreakdown)
        {
            if (_model.Basic > 0)            list.Add(("Basic Pay", _model.Basic, _model.YtdBasic));
            if (_model.Hra > 0)              list.Add(("House Rent Allowance", _model.Hra, _model.YtdHra));
            if (_model.SpecialAllowance > 0) list.Add(("Special Allowance", _model.SpecialAllowance, _model.YtdSpecialAllowance));
            if (_model.LtaAllowance > 0)     list.Add(("Leave Travel Allowance", _model.LtaAllowance, _model.YtdLtaAllowance));
            if (_model.MobileAllowance > 0)  list.Add(("Mobile Reimbursement", _model.MobileAllowance, _model.YtdMobileAllowance));
            if (_model.PetrolAllowance > 0)  list.Add(("Petrol Reimbursement", _model.PetrolAllowance, _model.YtdPetrolAllowance));
            if (_model.DriverAllowance > 0)  list.Add(("Driver Reimbursement", _model.DriverAllowance, _model.YtdDriverAllowance));
            if (_model.ProfessionalImprovementAllowance > 0) list.Add(("Professional Improvement Allowance", _model.ProfessionalImprovementAllowance, _model.YtdProfessionalImprovementAllowance));
            if (_model.InternetAllowance > 0) list.Add(("Internet Reimbursement", _model.InternetAllowance, _model.YtdInternetAllowance));
            if (_model.MealAllowance > 0)    list.Add(("Meal Voucher", _model.MealAllowance, _model.YtdMealAllowance));
        }
        else
        {
            list.Add(("Gross Pay", _model.GrossPay, _model.YtdGrossPay));
        }
        if (_model.BonusAmount > 0)           list.Add(("Bonus", _model.BonusAmount, _model.YtdBonusAmount));
        if (_model.ReimbursementAmount > 0)   list.Add(("Reimbursement", _model.ReimbursementAmount, _model.YtdReimbursementAmount));
        if (_model.GratuityAmount > 0)        list.Add(("Gratuity", _model.GratuityAmount, _model.YtdGratuityAmount));
        if (_model.LeaveEncashmentAmount > 0) list.Add(("Leave Encashment", _model.LeaveEncashmentAmount, _model.YtdLeaveEncashmentAmount));
        return list;
    }

    private List<(string Lbl, decimal Amt, decimal Ytd)> BuildDeductions()
    {
        var list = new List<(string, decimal, decimal)>
        {
            ("Provident Fund", _model.PfEmployeeContribution, _model.YtdPfEmployeeContribution),
            ("Professional Tax", _model.ProfessionalTaxDeducted, _model.YtdProfessionalTaxDeducted),
            ("ESI", _model.EsiEmployeeDeduction, _model.YtdEsiEmployeeDeduction),
            ("Income Tax (TDS)", _model.TaxDeducted, _model.YtdTaxDeducted),
        };
        if (_model.LoanDeduction > 0) list.Add(("Loan EMI", _model.LoanDeduction, _model.YtdLoanDeduction));
        if (_model.LopDeduction > 0)  list.Add(($"Loss of Pay ({_model.LopDays} days)", _model.LopDeduction, _model.YtdLopDeduction));
        return list;
    }

    private static string ToWords(decimal amount)
    {
        long intPart = (long)Math.Floor(amount);
        int paise    = (int)Math.Round((amount - intPart) * 100);
        string result = "Rupees " + IndianWords(intPart);
        if (paise > 0) result += " And " + IndianWords(paise) + " Paise";
        return result + " Only.";
    }

    private static string IndianWords(long n)
    {
        if (n == 0) return "Zero";
        string[] ones = { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine",
                           "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen",
                           "Seventeen", "Eighteen", "Nineteen" };
        string[] tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };
        var sb = new System.Text.StringBuilder();
        if (n >= 10_000_000) { sb.Append(IndianWords(n / 10_000_000)).Append(" Crore "); n %= 10_000_000; }
        if (n >= 100_000)    { sb.Append(IndianWords(n / 100_000)).Append(" Lakh ");    n %= 100_000; }
        if (n >= 1_000)      { sb.Append(IndianWords(n / 1_000)).Append(" Thousand ");  n %= 1_000; }
        if (n >= 100)        { sb.Append(ones[n / 100]).Append(" Hundred "); n %= 100; }
        if (n >= 20)         { sb.Append(tens[n / 10]).Append(' '); n %= 10; }
        if (n > 0)           { sb.Append(ones[n]).Append(' '); }
        return sb.ToString().Trim();
    }
}
