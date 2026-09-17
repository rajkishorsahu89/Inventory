using ERP.Modules.Payroll.Application.Gratuity.GetGratuityEstimate;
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

    [HttpGet("{employeeId:guid}")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<GratuityEstimateDto>> GetEstimate(
        Guid employeeId, [FromQuery] DateOnly asOfDate, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetGratuityEstimateQuery(employeeId, asOfDate), cancellationToken));
}
