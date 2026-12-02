using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Reports.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/scheduled-reports")]
[Authorize]
public class ScheduledReportsController : ControllerBase
{
    private readonly IScheduledReportsService _reports;
    private readonly ITenantContext _tenant;

    public ScheduledReportsController(IScheduledReportsService reports, ITenantContext tenant)
    {
        _reports = reports;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _reports.GetAll(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateScheduledReportRequest request, CancellationToken ct)
        => Ok(new { id = await _reports.Create(_tenant.TenantId, request, ct) });

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateScheduledReportRequest request, CancellationToken ct)
    {
        await _reports.Update(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/toggle")]
    public async Task<IActionResult> Toggle(Guid id, CancellationToken ct)
    {
        await _reports.Toggle(id, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _reports.Delete(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/runs")]
    public async Task<IActionResult> GetRunHistory(Guid id, CancellationToken ct)
        => Ok(await _reports.GetRunHistory(id, ct));

    [HttpPost("preview")]
    public IActionResult Preview([FromBody] PreviewReportRequest request)
        => Ok(_reports.Preview(request.ReportType, request.Parameters));
}
