using ERP.Api.Reports;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// HR-facing business reports — same generate-on-demand-and-stream shape as the
// Payroll/Tax/Benefits compliance export controllers, nothing persisted server-side.
[ApiController]
[Route("api/hr/reports")]
[Authorize]
[RequireModule("HR")]
public class LeaveReportsController : ControllerBase
{
    private readonly LeaveLiabilityCsvBuilder _leaveLiabilityCsvBuilder;

    public LeaveReportsController(LeaveLiabilityCsvBuilder leaveLiabilityCsvBuilder)
    {
        _leaveLiabilityCsvBuilder = leaveLiabilityCsvBuilder;
    }

    [HttpGet("leave-liability")]
    [RequirePermission("Leave.View")]
    public async Task<IActionResult> GetLeaveLiability(int year, CancellationToken cancellationToken)
    {
        var file = await _leaveLiabilityCsvBuilder.Build(year, cancellationToken);
        return File(file, "text/csv", $"Leave-Liability-{year}.csv");
    }
}
