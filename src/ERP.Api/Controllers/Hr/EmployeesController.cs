using ERP.Modules.HR.Application.Employees.CreateEmployee;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/employees")]
[Authorize]
// Module/permission entitlement checks (§3.4) attach here once ERP.Platform.Entitlement exists.
public class EmployeesController : ControllerBase
{
    private readonly IMediator _mediator;

    public EmployeesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { id }, id);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeesQuery(), cancellationToken));
}
