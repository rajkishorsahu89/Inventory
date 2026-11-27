using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Application;
using ERP.Modules.Projects.Application.Attachments;
using ERP.Modules.Projects.Application.Expenses;
using ERP.Modules.Projects.Application.Health;
using ERP.Modules.Projects.Application.Milestones.CompleteMilestone;
using ERP.Modules.Projects.Application.Resources;
using ERP.Modules.Projects.Application.Milestones.CreateMilestone;
using ERP.Modules.Projects.Application.Milestones.GetMilestones;
using ERP.Modules.Projects.Application.Milestones.DeleteMilestone;
using ERP.Modules.Projects.Application.Milestones.UpdateMilestone;
using ERP.Modules.Projects.Application.Notes.AddNote;
using ERP.Modules.Projects.Application.Notes.GetNotes;
using ERP.Modules.Projects.Application.Projects.AddMember;
using ERP.Modules.Projects.Application.Projects.CreateProject;
using ERP.Modules.Projects.Application.Projects.DeleteProject;
using ERP.Modules.Projects.Application.Projects.GetProject;
using ERP.Modules.Projects.Application.Projects.GetProjects;
using ERP.Modules.Projects.Application.Projects.RemoveMember;
using ERP.Modules.Projects.Application.Projects.UpdateProject;
using ERP.Modules.Projects.Application.Notes.DeleteNote;
using ERP.Modules.Projects.Application.Notes.UpdateNote;
using ERP.Modules.Projects.Application.Tasks.AddTaskComment;
using ERP.Modules.Projects.Application.Tasks.CreateTask;
using ERP.Modules.Projects.Application.Tasks.DeleteTask;
using ERP.Modules.Projects.Application.Tasks.DeleteTaskComment;
using ERP.Modules.Projects.Application.Tasks.GetTaskComments;
using ERP.Modules.Projects.Application.Tasks.GetTasks;
using ERP.Modules.Projects.Application.Tasks.UpdateTask;
using ERP.Modules.Projects.Application.Tasks.UpdateTaskComment;
using ERP.Modules.Projects.Application.Tasks.UpdateTaskStatus;
using ERP.Modules.Projects.Domain.Projects;
using ERP.Modules.Projects.Domain.Tasks;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Projects;

[ApiController]
[Route("api/projects")]
[Authorize]
[RequireModule("PROJECTS")]
public class ProjectsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IProjectTimeService _timeService;
    private readonly IProjectExpenseService _expenses;
    private readonly ITaskAttachmentService _attachments;
    private readonly IProjectHealthService _health;
    private readonly IResourceUtilisationService _resources;
    private readonly ITenantContext _tenant;

    public ProjectsController(IMediator mediator, IProjectTimeService timeService,
        IProjectExpenseService expenses, ITaskAttachmentService attachments,
        IProjectHealthService health, IResourceUtilisationService resources,
        ITenantContext tenant)
    {
        _mediator = mediator;
        _timeService = timeService;
        _expenses = expenses;
        _attachments = attachments;
        _health = health;
        _resources = resources;
        _tenant = tenant;
    }

    [HttpGet]
    [RequirePermission("Project.View")]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetProjectsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Project.View")]
    public async Task<ActionResult<ProjectDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var project = await _mediator.Send(new GetProjectQuery(id), cancellationToken);
        return project is null ? NotFound() : Ok(project);
    }

    [HttpPost]
    [RequirePermission("Project.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateProjectRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new CreateProjectCommand(body.Name, body.Description, body.Status, body.StartDate, body.EndDate, body.Budget, body.OwnerId, body.ContractId, body.SalesOrderId),
            cancellationToken));

    [HttpPut("{id:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> Update(Guid id, CreateProjectRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateProjectCommand(id, body.Name, body.Description, body.Status, body.StartDate, body.EndDate, body.Budget, body.OwnerId, body.ContractId, body.SalesOrderId),
            cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteProjectCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/members")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> AddMember(Guid id, MemberRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AddMemberCommand(id, body.UserId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RemoveMemberCommand(id, userId), cancellationToken);
        return NoContent();
    }

    // ── Tasks ────────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/tasks")]
    [RequirePermission("Project.View")]
    public async Task<ActionResult<IReadOnlyList<ProjectTaskDto>>> GetTasks(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTasksQuery(id), cancellationToken));

    [HttpPost("{id:guid}/tasks")]
    [RequirePermission("Project.Manage")]
    public async Task<ActionResult<Guid>> CreateTask(Guid id, CreateTaskRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new CreateTaskCommand(id, body.Title, body.Description, body.Priority, body.AssigneeId, body.DueDate, body.Status, body.DependsOnTaskId),
            cancellationToken));

    [HttpPut("{id:guid}/tasks/{taskId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UpdateTask(Guid id, Guid taskId, UpdateTaskRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(
            new UpdateTaskCommand(id, taskId, body.Title, body.Description, body.Priority, body.AssigneeId, body.DueDate, body.DependsOnTaskId),
            cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/tasks/{taskId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> DeleteTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/tasks/{taskId:guid}/status")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UpdateTaskStatus(Guid id, Guid taskId, UpdateTaskStatusRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateTaskStatusCommand(id, taskId, body.Status), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/tasks/{taskId:guid}/comments")]
    [RequirePermission("Project.View")]
    public async Task<ActionResult<IReadOnlyList<TaskCommentDto>>> GetTaskComments(Guid id, Guid taskId, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetTaskCommentsQuery(id, taskId), cancellationToken));

    [HttpPost("{id:guid}/tasks/{taskId:guid}/comments")]
    [RequirePermission("Project.Manage")]
    public async Task<ActionResult<Guid>> AddTaskComment(Guid id, Guid taskId, AddTaskCommentRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new AddTaskCommentCommand(id, taskId, body.Text), cancellationToken));

    [HttpPut("{id:guid}/tasks/{taskId:guid}/comments/{commentId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UpdateTaskComment(Guid id, Guid taskId, Guid commentId, AddTaskCommentRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateTaskCommentCommand(id, taskId, commentId, body.Text), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/tasks/{taskId:guid}/comments/{commentId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> DeleteTaskComment(Guid id, Guid taskId, Guid commentId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteTaskCommentCommand(id, taskId, commentId), cancellationToken);
        return NoContent();
    }

    // ── Milestones ────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/milestones")]
    [RequirePermission("Project.View")]
    public async Task<ActionResult<IReadOnlyList<MilestoneDto>>> GetMilestones(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetMilestonesQuery(id), cancellationToken));

    [HttpPost("{id:guid}/milestones")]
    [RequirePermission("Project.Manage")]
    public async Task<ActionResult<Guid>> CreateMilestone(Guid id, CreateMilestoneRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateMilestoneCommand(id, body.Title, body.DueDate), cancellationToken));

    [HttpPut("{id:guid}/milestones/{milestoneId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UpdateMilestone(Guid id, Guid milestoneId, UpdateMilestoneRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateMilestoneCommand(id, milestoneId, body.Title, body.DueDate), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/milestones/{milestoneId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> DeleteMilestone(Guid id, Guid milestoneId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteMilestoneCommand(id, milestoneId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/milestones/{milestoneId:guid}/complete")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> CompleteMilestone(Guid id, Guid milestoneId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CompleteMilestoneCommand(id, milestoneId), cancellationToken);
        return NoContent();
    }

    // ── Notes ─────────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/notes")]
    [RequirePermission("Project.View")]
    public async Task<ActionResult<IReadOnlyList<ProjectNoteDto>>> GetNotes(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetNotesQuery(id), cancellationToken));

    [HttpPost("{id:guid}/notes")]
    [RequirePermission("Project.Manage")]
    public async Task<ActionResult<Guid>> AddNote(Guid id, AddNoteRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new AddNoteCommand(id, body.Text), cancellationToken));

    [HttpPut("{id:guid}/notes/{noteId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UpdateNote(Guid id, Guid noteId, AddNoteRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateNoteCommand(id, noteId, body.Text), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/notes/{noteId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> DeleteNote(Guid id, Guid noteId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteNoteCommand(id, noteId), cancellationToken);
        return NoContent();
    }

    // ── Time Entries ──────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/time-entries")]
    public async Task<IActionResult> GetTimeEntries(Guid id, CancellationToken cancellationToken)
        => Ok(await _timeService.GetEntries(id, cancellationToken));

    [HttpGet("time-entries")]
    public async Task<IActionResult> GetAllTimeEntries(CancellationToken cancellationToken)
        => Ok(await _timeService.GetAllEntries(cancellationToken));

    [HttpPost("{id:guid}/time-entries")]
    public async Task<IActionResult> LogTime(Guid id, [FromBody] LogTimeRequest request, CancellationToken cancellationToken)
    {
        var entryId = await _timeService.LogTime(_tenant.TenantId, request with { ProjectId = id }, cancellationToken);
        return Ok(new { id = entryId });
    }

    [HttpPost("time-entries/{entryId:guid}/approve")]
    public async Task<IActionResult> ApproveTimeEntry(Guid entryId, CancellationToken cancellationToken)
    {
        await _timeService.ApproveEntry(entryId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("time-entries/{entryId:guid}")]
    public async Task<IActionResult> DeleteTimeEntry(Guid entryId, CancellationToken cancellationToken)
    {
        await _timeService.DeleteEntry(entryId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/billing-summary")]
    public async Task<IActionResult> GetBillingSummary(Guid id, CancellationToken cancellationToken)
    {
        var summary = await _timeService.GetBillingSummary(id, cancellationToken);
        return summary is null ? NotFound() : Ok(summary);
    }

    // ── Expenses ──────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/expenses")]
    [RequirePermission("Project.View")]
    public async Task<IActionResult> GetExpenses(Guid id, CancellationToken cancellationToken)
        => Ok(await _expenses.GetByProject(id, cancellationToken));

    [HttpGet("{id:guid}/budget-summary")]
    [RequirePermission("Project.View")]
    public async Task<IActionResult> GetBudgetSummary(Guid id, CancellationToken cancellationToken)
    {
        var summary = await _expenses.GetBudgetSummary(id, cancellationToken);
        return summary is null ? NotFound() : Ok(summary);
    }

    [HttpPost("{id:guid}/expenses")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> CreateExpense(Guid id, [FromBody] CreateExpenseRequest body, CancellationToken cancellationToken)
    {
        var expenseId = await _expenses.Create(_tenant.TenantId, id, body, cancellationToken);
        return Ok(new { id = expenseId });
    }

    [HttpPut("{id:guid}/expenses/{expenseId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UpdateExpense(Guid id, Guid expenseId, [FromBody] UpdateExpenseRequest body, CancellationToken cancellationToken)
    {
        await _expenses.Update(_tenant.TenantId, expenseId, body, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/expenses/{expenseId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> DeleteExpense(Guid id, Guid expenseId, CancellationToken cancellationToken)
    {
        await _expenses.Delete(_tenant.TenantId, expenseId, cancellationToken);
        return NoContent();
    }

    // ── Attachments ───────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/tasks/{taskId:guid}/attachments")]
    [RequirePermission("Project.View")]
    public async Task<IActionResult> GetAttachments(Guid id, Guid taskId, CancellationToken cancellationToken)
        => Ok(await _attachments.GetByTask(taskId, cancellationToken));

    [HttpPost("{id:guid}/tasks/{taskId:guid}/attachments")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> UploadAttachment(Guid id, Guid taskId, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest("No file provided.");
        var uploaderName = User.Identity?.Name ?? "Unknown";
        await using var stream = file.OpenReadStream();
        var attachmentId = await _attachments.Upload(_tenant.TenantId, id, taskId,
            file.FileName, file.ContentType, file.Length, uploaderName, stream, cancellationToken);
        return Ok(new { id = attachmentId });
    }

    [HttpGet("{id:guid}/tasks/{taskId:guid}/attachments/{attachmentId:guid}/download")]
    [RequirePermission("Project.View")]
    public async Task<IActionResult> DownloadAttachment(Guid id, Guid taskId, Guid attachmentId, CancellationToken cancellationToken)
    {
        var (stream, fileName, contentType) = await _attachments.Download(attachmentId, cancellationToken);
        return File(stream, contentType, fileName);
    }

    [HttpDelete("{id:guid}/tasks/{taskId:guid}/attachments/{attachmentId:guid}")]
    [RequirePermission("Project.Manage")]
    public async Task<IActionResult> DeleteAttachment(Guid id, Guid taskId, Guid attachmentId, CancellationToken cancellationToken)
    {
        await _attachments.Delete(_tenant.TenantId, attachmentId, cancellationToken);
        return NoContent();
    }

    // ── Health ────────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/health")]
    [RequirePermission("Project.View")]
    public async Task<IActionResult> GetHealth(Guid id, CancellationToken cancellationToken)
    {
        var health = await _health.GetHealth(id, cancellationToken);
        return health is null ? NotFound() : Ok(health);
    }

    // ── Resource Utilisation ──────────────────────────────────────────────────

    [HttpGet("resource-utilisation")]
    [RequirePermission("Project.View")]
    public async Task<IActionResult> GetResourceUtilisation(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = from ?? today.AddDays(-30);
        var toDate = to ?? today;
        return Ok(await _resources.GetUtilisation(fromDate, toDate, cancellationToken));
    }
}

public record CreateProjectRequest(
    string Name,
    string Description,
    ProjectStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    Guid? OwnerId,
    Guid? ContractId = null,
    Guid? SalesOrderId = null);

public record CreateTaskRequest(
    string Title,
    string Description,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    ProjectTaskStatus Status = ProjectTaskStatus.ToDo,
    Guid? DependsOnTaskId = null);

public record UpdateTaskRequest(
    string Title,
    string Description,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    Guid? DependsOnTaskId = null);

public record AddTaskCommentRequest(string Text);

public record UpdateTaskStatusRequest(ProjectTaskStatus Status);

public record CreateMilestoneRequest(string Title, DateOnly DueDate);

public record UpdateMilestoneRequest(string Title, DateOnly DueDate);

public record AddNoteRequest(string Text);

public record MemberRequest(Guid UserId);
