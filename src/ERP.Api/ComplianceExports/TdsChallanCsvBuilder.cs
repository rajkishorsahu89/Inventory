using System.Text;
using ERP.BuildingBlocks.Compliance;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForQuarter;
using ERP.Platform.Organisations;
using MediatR;

namespace ERP.Api.ComplianceExports;

// Monthly TDS challan summary (ITNS 281 style) for Section 192 salary TDS.
// Reuses GetPayrollItemsForQuarterQuery (which already queries the requested
// calendar-year/month range) and filters to the single requested month. No new
// repository method needed. Output is a pipe-delimited text that an employer's
// compliance team can use to verify amounts before depositing via NSDL/TIN portal.
public class TdsChallanCsvBuilder
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;
    private readonly IOrganisationComplianceService _organisationComplianceService;

    public TdsChallanCsvBuilder(
        IMediator mediator,
        ITenantContext tenantContext,
        IOrganisationDirectory organisationDirectory,
        IOrganisationComplianceService organisationComplianceService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _organisationDirectory = organisationDirectory;
        _organisationComplianceService = organisationComplianceService;
    }

    public async Task<byte[]?> Build(int month, int year, CancellationToken cancellationToken)
    {
        var (fyStartYear, quarter) = GetFyAndQuarter(month, year);

        // Reuse the quarterly query; it already projects GrossPay + TaxDeducted.
        var quarterItems = await _mediator.Send(
            new GetPayrollItemsForQuarterQuery(fyStartYear, quarter), cancellationToken);

        // Filter to the requested month only.
        var monthItems = quarterItems
            .Where(i => i.PayPeriodMonth == month && i.PayPeriodYear == year)
            .ToList();

        if (monthItems.Count == 0)
            return null;

        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var employeeById = employees.ToDictionary(e => e.Id);

        var orgName = await _organisationDirectory.GetName(_tenantContext.TenantId, cancellationToken) ?? "Your organisation";
        var compliance = await _organisationComplianceService.Get(_tenantContext.TenantId, cancellationToken);

        var tan = compliance?.Tan ?? "Not Available";
        var pan = compliance?.Pan ?? "Not Available";

        // Assessment year is FY+1 (e.g. FY 2025-26 → AY 2026-27)
        var assessmentYear = $"{fyStartYear + 1}-{(fyStartYear + 2) % 100:D2}";
        var monthLabel = new DateOnly(year, month, 1).ToString("MMM yyyy");

        // Aggregate per employee (Regular + OffCycle both possible in one month)
        var rows = monthItems
            .GroupBy(i => i.EmployeeId)
            .Select((g, idx) =>
            {
                employeeById.TryGetValue(g.Key, out var emp);
                var empPan = emp?.Pan;
                var validPan = Pan.IsValid(empPan) && !string.IsNullOrWhiteSpace(empPan);
                return new
                {
                    SlNo = idx + 1,
                    EmployeePan = validPan ? empPan! : string.Empty,
                    PanStatus = validPan ? "Valid" : "Not Available",
                    EmployeeName = emp is null ? "Unknown" : $"{emp.FirstName} {emp.LastName}",
                    GrossPay = g.Sum(i => i.GrossPay),
                    TaxDeducted = g.Sum(i => i.TaxDeducted),
                };
            })
            .OrderBy(r => r.SlNo)
            .ToList();

        var totalGross = rows.Sum(r => r.GrossPay);
        var totalTds = rows.Sum(r => r.TaxDeducted);

        var sb = new StringBuilder();

        // ---- Challan header (ITNS 281 reference fields) ----
        sb.AppendLine("SECTION|192|Nature of Payment|Salary");
        sb.AppendLine($"DEDUCTOR_NAME|{orgName}|TAN|{tan}|PAN|{pan}");
        sb.AppendLine($"MONTH|{monthLabel}|ASSESSMENT_YEAR|{assessmentYear}");
        sb.AppendLine($"TOTAL_GROSS_SALARY|{totalGross:F2}|TOTAL_TDS_DEDUCTED|{totalTds:F2}");
        sb.AppendLine();

        // ---- Deductee-wise detail ----
        sb.AppendLine("SlNo|EmployeePAN|PANStatus|EmployeeName|GrossSalary|TDSDeducted|");
        foreach (var row in rows)
            sb.AppendLine($"{row.SlNo}|{row.EmployeePan}|{row.PanStatus}|{row.EmployeeName}|{row.GrossPay:F2}|{row.TaxDeducted:F2}|");

        sb.AppendLine();
        sb.AppendLine($"CHALLAN_AMOUNT|{totalTds:F2}|NOTE|Deposit via ITNS 281 at NSDL/TIN portal before 7th of next month.");

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    // Maps a calendar month+year to its Indian FY start year and 24Q quarter number.
    private static (int FyStartYear, int Quarter) GetFyAndQuarter(int month, int year)
    {
        // Indian FY: Apr (m=4) of year Y to Mar (m=3) of year Y+1.
        // Q1 Apr-Jun (fy year), Q2 Jul-Sep, Q3 Oct-Dec, Q4 Jan-Mar (fy year+1)
        return month switch
        {
            >= 4 and <= 6 => (year, 1),
            >= 7 and <= 9 => (year, 2),
            >= 10 and <= 12 => (year, 3),
            >= 1 and <= 3 => (year - 1, 4),
            _ => throw new ArgumentOutOfRangeException(nameof(month))
        };
    }
}
