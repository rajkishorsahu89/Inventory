using System.Text;
using ERP.BuildingBlocks.Compliance;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Time;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForQuarter;
using ERP.Platform.Organisations;
using MediatR;

namespace ERP.Api.ComplianceExports;

// Correct informational structure for Form 24Q (quarterly TDS return) — a flat
// pipe-delimited file, structurally correct but not NSDL FVU-validated. One row per
// deductee per quarter (aggregated across that quarter's months, a simplification
// of the real per-deduction return). A CA/compliance review is required before
// actual filing. No CSV library used — this is a fixed-delimiter format, and
// nothing in this codebase references one.
public class Form24QFileBuilder
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IOrganisationDirectory _organisationDirectory;
    private readonly IOrganisationComplianceService _organisationComplianceService;

    public Form24QFileBuilder(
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

    public async Task<byte[]?> Build(int financialYearStartYear, int quarter, CancellationToken cancellationToken)
    {
        var items = await _mediator.Send(new GetPayrollItemsForQuarterQuery(financialYearStartYear, quarter), cancellationToken);
        if (items.Count == 0)
            return null;

        var employees = await _mediator.Send(new GetEmployeesQuery(), cancellationToken);
        var employeeById = employees.ToDictionary(e => e.Id);

        var (_, quarterEnd) = QuarterRange(financialYearStartYear, quarter);

        var rows = items
            .GroupBy(i => i.EmployeeId)
            .Select((g, index) =>
            {
                employeeById.TryGetValue(g.Key, out var employee);
                var pan = employee?.Pan;
                var isValidPan = Pan.IsValid(pan) && !string.IsNullOrWhiteSpace(pan);

                return new Form24QRow(
                    SlNo: index + 1,
                    EmployeePan: isValidPan ? pan! : string.Empty,
                    PanStatus: isValidPan ? "Valid" : "Not Available",
                    EmployeeName: employee is null ? "Unknown employee" : $"{employee.FirstName} {employee.LastName}",
                    Section: "192",
                    AmountPaidOrCredited: g.Sum(i => i.GrossPay),
                    TaxDeducted: g.Sum(i => i.TaxDeducted),
                    DateOfDeduction: quarterEnd);
            })
            .OrderBy(r => r.SlNo)
            .ToList();

        var organisationName = await _organisationDirectory.GetName(_tenantContext.TenantId, cancellationToken) ?? "Your organisation";
        var complianceProfile = await _organisationComplianceService.Get(_tenantContext.TenantId, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine($"DEDUCTOR|{organisationName}|TAN:{complianceProfile?.Tan ?? "Not Available"}|PAN:{complianceProfile?.Pan ?? "Not Available"}|FY:{FinancialYear.ToDisplayString(financialYearStartYear)}|Q{quarter}|");
        sb.AppendLine("SlNo|EmployeePAN|PANStatus|EmployeeName|Section|AmountPaidOrCredited|TaxDeducted|DateOfDeduction|");
        foreach (var row in rows)
        {
            sb.AppendLine(
                $"{row.SlNo}|{row.EmployeePan}|{row.PanStatus}|{row.EmployeeName}|{row.Section}|{row.AmountPaidOrCredited:F2}|{row.TaxDeducted:F2}|{row.DateOfDeduction:yyyy-MM-dd}|");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static (DateOnly Start, DateOnly End) QuarterRange(int financialYearStartYear, int quarter) => quarter switch
    {
        1 => (new DateOnly(financialYearStartYear, 4, 1), new DateOnly(financialYearStartYear, 6, 30)),
        2 => (new DateOnly(financialYearStartYear, 7, 1), new DateOnly(financialYearStartYear, 9, 30)),
        3 => (new DateOnly(financialYearStartYear, 10, 1), new DateOnly(financialYearStartYear, 12, 31)),
        4 => (new DateOnly(financialYearStartYear + 1, 1, 1), new DateOnly(financialYearStartYear + 1, 3, 31)),
        _ => throw new ArgumentOutOfRangeException(nameof(quarter), "Quarter must be between 1 and 4.")
    };
}
