using ERP.Api.ComplianceExports;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

// Payroll-owned compliance/finance exports — currently just the salary bank
// transfer file. Same generate-on-demand-and-stream shape as the Tax/Benefits
// compliance export controllers: nothing is persisted server-side.
[ApiController]
[Route("api/payroll/compliance-exports")]
[Authorize]
[RequireModule("PAYROLL")]
public class PayrollComplianceExportsController : ControllerBase
{
    private readonly SalaryBankFileBuilder _salaryBankFileBuilder;

    public PayrollComplianceExportsController(SalaryBankFileBuilder salaryBankFileBuilder)
    {
        _salaryBankFileBuilder = salaryBankFileBuilder;
    }

    [HttpGet("salary-bank-file/run/{payrollRunId:guid}")]
    [RequirePermission("SalaryBankFile.Export")]
    public async Task<IActionResult> GetSalaryBankFile(Guid payrollRunId, CancellationToken cancellationToken)
    {
        var file = await _salaryBankFileBuilder.Build(payrollRunId, cancellationToken);
        return file is null ? NotFound() : File(file, "text/csv", $"Salary-Bank-File-{payrollRunId}.csv");
    }
}
