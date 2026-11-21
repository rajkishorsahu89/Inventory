using ERP.Api.ComplianceExports;
using ERP.Api.Documents;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

// Indian statutory compliance exports — Form 16, Form 24Q. Every export here is
// structurally correct, not government-portal validated — see each builder's own
// doc comment. Generate-on-demand-and-stream, same as payslip PDFs: nothing is
// persisted, so regenerating any period reproduces the same output unless the
// underlying payroll data was itself later corrected.
[ApiController]
[Route("api/compliance-exports")]
[Authorize]
[RequireModule("TAX")]
public class ComplianceExportsController : ControllerBase
{
    private readonly Form16PdfBuilder _form16PdfBuilder;
    private readonly Form24QFileBuilder _form24QFileBuilder;
    private readonly TdsChallanCsvBuilder _tdsChallanCsvBuilder;

    public ComplianceExportsController(
        Form16PdfBuilder form16PdfBuilder,
        Form24QFileBuilder form24QFileBuilder,
        TdsChallanCsvBuilder tdsChallanCsvBuilder)
    {
        _form16PdfBuilder = form16PdfBuilder;
        _form24QFileBuilder = form24QFileBuilder;
        _tdsChallanCsvBuilder = tdsChallanCsvBuilder;
    }

    [HttpGet("form16/employee/{employeeId:guid}/fy/{financialYearStartYear:int}")]
    [RequirePermission("TaxCompliance.Export")]
    public async Task<IActionResult> GetForm16(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
    {
        var pdf = await _form16PdfBuilder.Build(employeeId, financialYearStartYear, cancellationToken);
        return pdf is null
            ? NotFound()
            : File(pdf, "application/pdf", $"Form16-{employeeId}-{financialYearStartYear}.pdf");
    }

    [HttpGet("form24q/fy/{financialYearStartYear:int}/quarter/{quarter:int}")]
    [RequirePermission("TaxCompliance.Export")]
    public async Task<IActionResult> GetForm24Q(int financialYearStartYear, int quarter, CancellationToken cancellationToken)
    {
        var file = await _form24QFileBuilder.Build(financialYearStartYear, quarter, cancellationToken);
        return file is null
            ? NotFound()
            : File(file, "text/plain", $"Form24Q-Q{quarter}-{financialYearStartYear}.txt");
    }

    [HttpGet("tds-challan/month/{month:int}/year/{year:int}")]
    [RequirePermission("TaxCompliance.Export")]
    public async Task<IActionResult> GetTdsChallan(int month, int year, CancellationToken cancellationToken)
    {
        if (month is < 1 or > 12)
            return BadRequest("Month must be between 1 and 12.");

        var file = await _tdsChallanCsvBuilder.Build(month, year, cancellationToken);
        return file is null
            ? NotFound()
            : File(file, "text/plain", $"TDS-Challan-{year}-{month:D2}.txt");
    }
}
