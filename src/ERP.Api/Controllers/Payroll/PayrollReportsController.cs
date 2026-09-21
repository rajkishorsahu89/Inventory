using ERP.Api.Reports;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

// Finance/audit-facing business reports, distinct from
// PayrollComplianceExportsController's statutory filings (bank file, PF/ESI/TDS
// returns) — same generate-on-demand-and-stream shape, nothing persisted server-side.
[ApiController]
[Route("api/payroll/reports")]
[Authorize]
[RequireModule("PAYROLL")]
public class PayrollReportsController : ControllerBase
{
    private readonly PayrollRegisterCsvBuilder _payrollRegisterCsvBuilder;

    public PayrollReportsController(PayrollRegisterCsvBuilder payrollRegisterCsvBuilder)
    {
        _payrollRegisterCsvBuilder = payrollRegisterCsvBuilder;
    }

    [HttpGet("register/run/{payrollRunId:guid}")]
    [RequirePermission("Payroll.View")]
    public async Task<IActionResult> GetPayrollRegister(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var file = await _payrollRegisterCsvBuilder.Build(payrollRunId, cancellationToken);
        return file is null ? NotFound() : File(file, "text/csv", $"Payroll-Register-{payrollRunId}.csv");
    }
}
