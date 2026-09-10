using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Modules.PlatformAdmin.Application.Audit.GetAuditLog;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/audit-log")]
[Authorize(AuthenticationSchemes = "AdminAuth")]
[RequirePlatformStaff]
public class AuditLogController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuditLogController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditLogEntryDto>>> GetRecent(int take, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAuditLogQuery(take == 0 ? 100 : take), cancellationToken));
}
