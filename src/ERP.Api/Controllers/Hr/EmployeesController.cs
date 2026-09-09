using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Employees.CreateEmployee;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.HR.Application.Employees.LinkEmployeeUser;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/employees")]
[Authorize]
[RequireModule("HR")] // §3.4 step 1: does this tenant have the module at all
public class EmployeesController : ControllerBase
{
    private readonly IMediator _mediator;

    public EmployeesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [RequirePermission("Employee.Create")] // §3.4 step 2: does this user have the specific permission
    public async Task<ActionResult<Guid>> Create(CreateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { id }, id);
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeesQuery(), cancellationToken));

    [HttpPost("{id:guid}/link-user")]
    [RequirePermission("Employee.LinkUser")]
    public async Task<IActionResult> LinkUser(Guid id, LinkEmployeeUserRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new LinkEmployeeUserCommand(id, body.UserId), cancellationToken);
        return NoContent();
    }
}

public record LinkEmployeeUserRequest(Guid UserId);
