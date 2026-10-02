using ERP.Modules.HR.Application.Training;
using TrainingEnrollmentDto = ERP.Modules.HR.Application.Training.EnrollmentDto;
using ERP.Modules.HR.Application.Training.ArchiveTraining;
using ERP.Modules.HR.Application.Training.CompleteEnrollment;
using ERP.Modules.HR.Application.Training.CreateTraining;
using ERP.Modules.HR.Application.Training.EnrollEmployee;
using ERP.Modules.HR.Application.Training.GetEnrollments;
using ERP.Modules.HR.Application.Training.GetTrainings;
using ERP.Modules.HR.Application.Training.PublishTraining;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Hr;

[ApiController]
[Route("api/hr/training")]
[Authorize]
[RequireModule("HR")]
public class TrainingController : ControllerBase
{
    private readonly IMediator _mediator;

    public TrainingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<TrainingDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTrainingsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Create(CreateTrainingRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateTrainingCommand(body.Title, body.Description, body.Category, body.DurationHours, body.ScheduledDate), cancellationToken));

    [HttpPost("{id:guid}/publish")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new PublishTrainingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ArchiveTrainingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/enrollments")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<TrainingEnrollmentDto>>> GetEnrollments(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEnrollmentsByTrainingQuery(id), cancellationToken));

    [HttpPost("{id:guid}/enroll")]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> Enroll(Guid id, EnrollRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new EnrollEmployeeCommand(id, body.EmployeeId), cancellationToken));

    [HttpPost("enrollments/{enrollmentId:guid}/complete")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Complete(Guid enrollmentId, CompleteEnrollmentRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CompleteEnrollmentCommand(enrollmentId, body.Score, body.Notes), cancellationToken);
        return NoContent();
    }
}

public record CreateTrainingRequest(string Title, string? Description, string? Category, int? DurationHours, DateOnly? ScheduledDate);
public record EnrollRequest(Guid EmployeeId);
public record CompleteEnrollmentRequest(int? Score, string? Notes);
