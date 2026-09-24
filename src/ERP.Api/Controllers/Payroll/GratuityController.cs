using ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimate;
using ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimates;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/gratuity")]
[Authorize]
[RequireModule("PAYROLL")]
public class GratuityController : ControllerBase
{
    private readonly IMediator _mediator;

    public GratuityController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Org-wide liability overview — every active employee's estimate as of one
    // date, for finance/HR to see accrued gratuity liability at a glance. Distinct
    // from the per-employee estimate below, which is the ad-hoc "what if" lookup
    // already on the employee detail page.
    [HttpGet]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<IReadOnlyList<GratuityEstimateSummaryDto>>> GetAll(
        [FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetGratuityEstimatesQuery(asOfDate), cancellationToken));

    [HttpGet("{employeeId:guid}")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<GratuityEstimateDto>> GetEstimate(
        Guid employeeId, [FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetGratuityEstimateQuery(employeeId, asOfDate), cancellationToken));
}
