using ERP.Modules.HR.Application.Certifications;
using ERP.Modules.HR.Application.Certifications.GetExpiringCertifications;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

// Per-employee certification CRUD lives on EmployeesController (see GetCertifications
// etc.) alongside Documents/Assets — this controller is only the org-wide
// "who needs to renew something soon" report, the same catalog-vs-per-employee
// split AssetsController/EmployeesController already use for Assets.
[ApiController]
[Route("api/hr/certifications")]
[Authorize]
[RequireModule("HR")]
public class CertificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public CertificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("expiring")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<ExpiringCertificationDto>>> GetExpiring(
        [FromQuery] int withinDays, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetExpiringCertificationsQuery(withinDays <= 0 ? 60 : withinDays), cancellationToken));
}
