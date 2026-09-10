using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Employees.CreateEmployee;
using ERP.Modules.HR.Application.Employees.GetEmployee;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.HR.Application.Employees.JobHistory;
using ERP.Modules.HR.Application.Employees.LinkEmployeeUser;
using ERP.Modules.HR.Application.Employees.OffboardEmployee;
using ERP.Modules.HR.Application.Employees.PriorEmployment;
using ERP.Modules.HR.Application.Employees.UpdateEmployee;
using ERP.Modules.HR.Application.Employees.UpdatePersonalDetails;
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

    [HttpGet("{id:guid}")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<EmployeeDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var employee = await _mediator.Send(new GetEmployeeQuery(id), cancellationToken);
        return employee is null ? NotFound() : Ok(employee);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Update(Guid id, UpdateEmployeeRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateEmployeeCommand(id, body.FirstName, body.LastName, body.Email, body.DateOfJoining, body.DepartmentId, body.DesignationId, body.BranchId, body.ManagerId),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/offboard")]
    [RequirePermission("Employee.Offboard")]
    public async Task<IActionResult> Offboard(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new OffboardEmployeeCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/link-user")]
    [RequirePermission("Employee.LinkUser")]
    public async Task<IActionResult> LinkUser(Guid id, LinkEmployeeUserRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new LinkEmployeeUserCommand(id, body.UserId), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/personal-details")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> UpdatePersonalDetails(Guid id, UpdatePersonalDetailsRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateEmployeePersonalDetailsCommand(
                id, body.DateOfBirth, body.Gender, body.MaritalStatus, body.BloodGroup,
                body.PersonalPhone, body.PersonalEmail, body.Address,
                body.EmergencyContactName, body.EmergencyContactRelationship, body.EmergencyContactPhone,
                body.NationalId, body.TaxId),
            cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/job-history")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeJobHistoryDto>>> GetJobHistory(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeeJobHistoryQuery(id), cancellationToken));

    [HttpGet("{id:guid}/prior-employment")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<PriorEmploymentDto>>> GetPriorEmployment(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetPriorEmploymentQuery(id), cancellationToken));

    [HttpPost("{id:guid}/prior-employment")]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> AddPriorEmployment(Guid id, AddPriorEmploymentRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new AddPriorEmploymentCommand(id, body.CompanyName, body.JobTitle, body.StartDate, body.EndDate),
            cancellationToken));
}

public record LinkEmployeeUserRequest(Guid UserId);

public record UpdateEmployeeRequest(
    string FirstName, string LastName, string Email, DateOnly DateOfJoining, Guid? DepartmentId, Guid? DesignationId, Guid? BranchId, Guid? ManagerId);

public record UpdatePersonalDetailsRequest(
    DateOnly? DateOfBirth,
    string? Gender,
    string? MaritalStatus,
    string? BloodGroup,
    string? PersonalPhone,
    string? PersonalEmail,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactRelationship,
    string? EmergencyContactPhone,
    string? NationalId,
    string? TaxId);

public record AddPriorEmploymentRequest(string CompanyName, string JobTitle, DateOnly StartDate, DateOnly? EndDate);
