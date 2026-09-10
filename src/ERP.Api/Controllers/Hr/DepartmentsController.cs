using ERP.Modules.HR.Application.Departments;
using ERP.Modules.HR.Application.Departments.CreateDepartment;
using ERP.Modules.HR.Application.Departments.DeleteDepartment;
using ERP.Modules.HR.Application.Departments.GetDepartments;
using ERP.Modules.HR.Application.Departments.UpdateDepartment;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/departments")]
[Authorize]
[RequireModule("HR")]
public class DepartmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public DepartmentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetDepartmentsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateDepartmentCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Update(Guid id, UpdateDepartmentRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateDepartmentCommand(id, body.Name), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteDepartmentCommand(id), cancellationToken);
        return NoContent();
    }
}

public record UpdateDepartmentRequest(string Name);
