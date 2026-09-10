using ERP.Modules.Payroll.Application.SalaryStructures.GetAllSalaryStructures;
using ERP.Modules.Payroll.Application.SalaryStructures.GetSalaryStructure;
using ERP.Modules.Payroll.Application.SalaryStructures.SetSalaryStructure;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Payroll;

[ApiController]
[Route("api/payroll/salary-structures")]
[Authorize]
[RequireModule("PAYROLL")] // §3.1: PAYROLL requires HR
public class SalaryStructuresController : ControllerBase
{
    private readonly IMediator _mediator;

    public SalaryStructuresController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [RequirePermission("SalaryStructure.Set")]
    public async Task<ActionResult<Guid>> Set(SetSalaryStructureCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpGet("{employeeId:guid}")]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<SalaryStructureDto>> Get(Guid employeeId, CancellationToken cancellationToken)
    {
        var structure = await _mediator.Send(new GetSalaryStructureQuery(employeeId), cancellationToken);
        return structure is null ? NotFound() : Ok(structure);
    }

    [HttpGet]
    [RequirePermission("SalaryStructure.View")]
    public async Task<ActionResult<IReadOnlyList<SalaryStructureDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllSalaryStructuresQuery(), cancellationToken));
}
