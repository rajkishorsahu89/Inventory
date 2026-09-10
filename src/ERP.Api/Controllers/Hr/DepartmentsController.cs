using ERP.Modules.HR.Application.Departments;
using ERP.Modules.HR.Application.Departments.CreateDepartment;
using ERP.Modules.HR.Application.Departments.GetDepartments;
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
}
