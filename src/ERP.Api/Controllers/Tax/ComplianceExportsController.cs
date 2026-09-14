using ERP.Api.Documents;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

// Indian statutory compliance exports — Form 16 (this phase), Form 24Q (next).
// Every export here is structurally correct, not government-portal validated — see
// each builder's own doc comment. Generate-on-demand-and-stream, same as payslip
// PDFs: nothing is persisted, so regenerating any period reproduces the same output
// unless the underlying payroll data was itself later corrected.
[ApiController]
[Route("api/compliance-exports")]
[Authorize]
[RequireModule("TAX")]
public class ComplianceExportsController : ControllerBase
{
    private readonly Form16PdfBuilder _form16PdfBuilder;

    public ComplianceExportsController(Form16PdfBuilder form16PdfBuilder)
    {
        _form16PdfBuilder = form16PdfBuilder;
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
}
