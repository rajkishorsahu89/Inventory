using ERP.Modules.HR.Application.Assets;
using ERP.Modules.HR.Application.Assets.GetAssetsForEmployee;
using ERP.Modules.HR.Application.Certifications;
using ERP.Modules.HR.Application.Certifications.AddCertification;
using ERP.Modules.HR.Application.Certifications.DeleteCertification;
using ERP.Modules.HR.Application.Certifications.GetCertificationsForEmployee;
using ERP.Modules.HR.Application.EmployeeCases;
using ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCasesForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.EmployeeSkills;
using ERP.Modules.HR.Application.EmployeeSkills.AssignEmployeeSkill;
using ERP.Modules.HR.Application.EmployeeSkills.GetEmployeeSkillsForEmployee;
using ERP.Modules.HR.Application.EmployeeSkills.RemoveEmployeeSkill;
using ERP.Modules.HR.Application.Employees.AssignEmployeeShift;
using ERP.Modules.HR.Application.Employees.ConfirmEmployee;
using ERP.Modules.HR.Application.Employees.GetPhoto;
using ERP.Modules.HR.Application.Employees.SetPhoto;
using ERP.Modules.HR.Application.Employees.CreateEmployee;
using ERP.Modules.HR.Application.Employees.ImportEmployees;
using ERP.Modules.HR.Application.Employees.Documents;
using ERP.Modules.HR.Application.Employees.GetEmployee;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.HR.Application.Employees.JobHistory;
using ERP.Modules.HR.Application.Employees.LinkEmployeeUser;
using ERP.Modules.HR.Application.Employees.OffboardEmployee;
using ERP.Modules.HR.Application.Employees.Dependents;
using ERP.Modules.HR.Application.Employees.Nominations;
using ERP.Modules.HR.Application.Employees.NoticePeriod;
using ERP.Modules.HR.Application.Employees.PriorEmployment;
using ERP.Modules.HR.Application.Employees.SetEmployeeProbation;
using ERP.Modules.HR.Application.Employees.UpdateEmployee;
using ERP.Modules.HR.Application.Employees.UpdatePersonalDetails;
using ERP.Modules.HR.Application.Offboarding;
using ERP.Modules.HR.Application.Onboarding;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Audit;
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
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantActivityLogger _activityLogger;

    public EmployeesController(
        IMediator mediator, ITenantContext tenantContext, ICurrentUserContext currentUserContext, ITenantActivityLogger activityLogger)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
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

    // Bulk creation via CSV — reuses Employee.Create (the same permission a
    // single manual "Add employee" needs), since importing 200 rows is the same
    // action as adding one, just more of it.
    [HttpPost("import")]
    [RequirePermission("Employee.Create")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<ImportEmployeesResult>> Import([FromForm] ImportEmployeesForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        using var reader = new StreamReader(form.File.OpenReadStream());
        var content = await reader.ReadToEndAsync(cancellationToken);
        var result = await _mediator.Send(new ImportEmployeesCommand(content), cancellationToken);
        return Ok(result);
    }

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
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "employee.offboarded", $"Offboarded employee {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/probation")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> SetProbation(Guid id, SetProbationRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SetEmployeeProbationCommand(id, body.ProbationEndDate), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/confirm")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ConfirmEmployeeCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "employee.confirmed", $"Confirmed employee {id} after probation.", cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/notice-period")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> StartNoticePeriod(Guid id, StartNoticePeriodRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new StartNoticePeriodCommand(id, body.ResignationDate, body.NoticePeriodDays), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "employee.notice_period_started",
            $"Notice period started for employee {id}. LWD: {body.ResignationDate.AddDays(body.NoticePeriodDays)}.", cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/notice-period")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> CancelNoticePeriod(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CancelNoticePeriodCommand(id), cancellationToken);
        await _activityLogger.Record(
            _tenantContext.TenantId, _currentUserContext.UserId, "employee.notice_period_cancelled",
            $"Notice period cancelled for employee {id}.", cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/shift")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> AssignShift(Guid id, AssignShiftRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AssignEmployeeShiftCommand(id, body.ShiftId), cancellationToken);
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
                body.NationalId, body.Pan, body.AadharNumber, body.PassportNumber, body.DrivingLicenseNumber, body.State,
                body.BankAccountNumber, body.BankIfscCode, body.BankAccountHolderName),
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

    [HttpGet("{id:guid}/documents")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDocumentDto>>> GetDocuments(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeeDocumentsQuery(id), cancellationToken));

    [HttpPost("{id:guid}/documents")]
    [RequirePermission("Employee.Update")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<ActionResult<Guid>> UploadDocument(Guid id, [FromForm] UploadDocumentForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        await using var stream = form.File.OpenReadStream();
        var documentId = await _mediator.Send(
            new UploadEmployeeDocumentCommand(id, form.File.FileName, form.File.ContentType, form.File.Length, form.Category, stream, form.RequiresSignature),
            cancellationToken);
        return Ok(documentId);
    }

    [HttpGet("{id:guid}/documents/{documentId:guid}/download")]
    [RequirePermission("Employee.View")]
    public async Task<IActionResult> DownloadDocument(Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        var download = await _mediator.Send(new DownloadEmployeeDocumentQuery(id, documentId), cancellationToken);
        return download is null ? NotFound() : File(download.Content, download.ContentType, download.FileName);
    }

    [HttpDelete("{id:guid}/documents/{documentId:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> DeleteDocument(Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteEmployeeDocumentCommand(id, documentId), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/onboarding-tasks")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<OnboardingTaskDto>>> GetOnboardingTasks(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOnboardingTasksQuery(id), cancellationToken));

    [HttpPost("{id:guid}/onboarding-tasks")]
    [RequirePermission("Employee.Onboard")]
    public async Task<ActionResult<Guid>> CreateOnboardingTask(Guid id, CreateOnboardingTaskRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateOnboardingTaskCommand(id, body.Title, body.Category, body.DueDate), cancellationToken));

    [HttpPost("{id:guid}/onboarding-tasks/{taskId:guid}/complete")]
    [RequirePermission("Employee.Onboard")]
    public async Task<IActionResult> CompleteOnboardingTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CompleteOnboardingTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/onboarding-tasks/{taskId:guid}/reopen")]
    [RequirePermission("Employee.Onboard")]
    public async Task<IActionResult> ReopenOnboardingTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReopenOnboardingTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/onboarding-tasks/{taskId:guid}")]
    [RequirePermission("Employee.Onboard")]
    public async Task<IActionResult> DeleteOnboardingTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteOnboardingTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/offboarding-tasks")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<OffboardingTaskDto>>> GetOffboardingTasks(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetOffboardingTasksQuery(id), cancellationToken));

    [HttpPost("{id:guid}/offboarding-tasks")]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> CreateOffboardingTask(Guid id, CreateOffboardingTaskRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new CreateOffboardingTaskCommand(id, body.Title, body.Category, body.DueDate), cancellationToken));

    [HttpPost("{id:guid}/offboarding-tasks/{taskId:guid}/complete")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> CompleteOffboardingTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CompleteOffboardingTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/offboarding-tasks/{taskId:guid}/reopen")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> ReopenOffboardingTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReopenOffboardingTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/offboarding-tasks/{taskId:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> DeleteOffboardingTask(Guid id, Guid taskId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteOffboardingTaskCommand(id, taskId), cancellationToken);
        return NoContent();
    }

    // Assets have their own Asset.View/Asset.Manage permissions (see
    // AssetsController) rather than reusing Employee.View — surfaced here too so
    // the employee detail page can show what a departing employee still holds,
    // the same "reconcile against offboarding" reasoning AssetsController documents.
    [HttpGet("{id:guid}/assets")]
    [RequirePermission("Asset.View")]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> GetAssets(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAssetsForEmployeeQuery(id), cancellationToken));

    // Exit interviews reuse Employee.View/Employee.Update — same reasoning as
    // onboarding/offboarding tasks: no distinct audience from the rest of this
    // controller, so no new permission code.
    [HttpGet("{id:guid}/exit-interview")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<ExitInterviewDto?>> GetExitInterview(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetExitInterviewQuery(id), cancellationToken));

    [HttpGet("{id:guid}/skills")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeSkillDto>>> GetSkills(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeeSkillsForEmployeeQuery(id), cancellationToken));

    [HttpPost("{id:guid}/skills")]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> AssignSkill(Guid id, AssignSkillRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new AssignEmployeeSkillCommand(id, body.SkillId, body.Proficiency), cancellationToken));

    [HttpDelete("{id:guid}/skills/{employeeSkillId:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> RemoveSkill(Guid id, Guid employeeSkillId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RemoveEmployeeSkillCommand(employeeSkillId), cancellationToken);
        return NoContent();
    }

    // Certifications are self-reported — an employee adds their own via ESS (see
    // EssController), but HR can view and manage them from here too, same as
    // Documents.
    [HttpGet("{id:guid}/certifications")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<CertificationDto>>> GetCertifications(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetCertificationsForEmployeeQuery(id), cancellationToken));

    [HttpPost("{id:guid}/certifications")]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> AddCertification(Guid id, AddCertificationRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new AddCertificationCommand(id, body.Name, body.IssuingOrganization, body.IssuedOn, body.ExpiresOn), cancellationToken));

    [HttpDelete("{id:guid}/certifications/{certificationId:guid}")]
    [RequirePermission("Employee.Update")]
    public async Task<IActionResult> DeleteCertification(Guid id, Guid certificationId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCertificationCommand(id, certificationId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/exit-interview")]
    [RequirePermission("Employee.Update")]
    public async Task<ActionResult<Guid>> RecordExitInterview(Guid id, RecordExitInterviewRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new RecordExitInterviewCommand(id, body.Reason, body.Feedback, body.RehireEligible, body.Sentiment), cancellationToken));

    [HttpPost("{id:guid}/photo")]
    [RequirePermission("Employee.Update")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadPhoto(Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file was uploaded." });

        var allowedTypes = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedTypes.Contains(extension))
            return BadRequest(new { error = "Only .jpg, .png, or .webp photos are allowed." });

        await using var stream = file.OpenReadStream();
        await _mediator.Send(new SetEmployeePhotoCommand(id, extension, stream), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/photo")]
    [RequirePermission("Employee.View")]
    public async Task<IActionResult> GetPhoto(Guid id, CancellationToken cancellationToken)
    {
        var stream = await _mediator.Send(new GetEmployeePhotoQuery(id), cancellationToken);
        if (stream is null)
            return NotFound();

        return File(stream, "image/jpeg");
    }

    // Own EmployeeCase.View permission, not Employee.View — see
    // EmployeeCasesController for why this stays Admin-only by default.
    [HttpGet("{id:guid}/cases")]
    [RequirePermission("EmployeeCase.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeCaseDto>>> GetCases(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetEmployeeCasesForEmployeeQuery(id), cancellationToken));

    [HttpGet("{id:guid}/dependents")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeDependentDto>>> GetDependents(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetDependentsQuery(id), cancellationToken));

    [HttpPost("{id:guid}/dependents")]
    [RequirePermission("Employee.Edit")]
    public async Task<ActionResult<Guid>> AddDependent(Guid id, AddDependentRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new AddDependentCommand(id, body.Name, body.Relationship, body.DateOfBirth, body.Gender),
            cancellationToken));

    [HttpPut("{id:guid}/dependents/{depId:guid}")]
    [RequirePermission("Employee.Edit")]
    public async Task<IActionResult> UpdateDependent(Guid id, Guid depId, AddDependentRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateDependentCommand(depId, body.Name, body.Relationship, body.DateOfBirth, body.Gender), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/dependents/{depId:guid}")]
    [RequirePermission("Employee.Edit")]
    public async Task<IActionResult> DeleteDependent(Guid id, Guid depId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteDependentCommand(depId), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/nominations")]
    [RequirePermission("Employee.View")]
    public async Task<ActionResult<IReadOnlyList<EmployeeNominationDto>>> GetNominations(Guid id, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetNominationsQuery(id), cancellationToken));

    [HttpPost("{id:guid}/nominations")]
    [RequirePermission("Employee.Edit")]
    public async Task<ActionResult<Guid>> AddNomination(Guid id, AddNominationRequest body, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(
            new AddNominationCommand(id, body.Name, body.Relationship, body.SharePercentage, body.NominationType, body.DateOfBirth),
            cancellationToken));

    [HttpPut("{id:guid}/nominations/{nomId:guid}")]
    [RequirePermission("Employee.Edit")]
    public async Task<IActionResult> UpdateNomination(Guid id, Guid nomId, AddNominationRequest body, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateNominationCommand(nomId, body.Name, body.Relationship, body.SharePercentage, body.NominationType, body.DateOfBirth), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/nominations/{nomId:guid}")]
    [RequirePermission("Employee.Edit")]
    public async Task<IActionResult> DeleteNomination(Guid id, Guid nomId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteNominationCommand(nomId), cancellationToken);
        return NoContent();
    }
}

public class UploadDocumentForm
{
    public IFormFile? File { get; set; }
    public string Category { get; set; } = "Other";
    public bool RequiresSignature { get; set; }
}

public class ImportEmployeesForm
{
    public IFormFile? File { get; set; }
}

public record LinkEmployeeUserRequest(Guid UserId);

public record AssignShiftRequest(Guid? ShiftId);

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
    string? Pan,
    string? AadharNumber,
    string? PassportNumber,
    string? DrivingLicenseNumber,
    string? State,
    string? BankAccountNumber,
    string? BankIfscCode,
    string? BankAccountHolderName);

public record AddPriorEmploymentRequest(string CompanyName, string JobTitle, DateOnly StartDate, DateOnly? EndDate);

public record AddDependentRequest(string Name, string Relationship, DateOnly? DateOfBirth, string? Gender);

public record AddNominationRequest(string Name, string Relationship, decimal SharePercentage, string NominationType, DateOnly? DateOfBirth);

public record SetProbationRequest(DateOnly? ProbationEndDate);

public record StartNoticePeriodRequest(DateOnly ResignationDate, int NoticePeriodDays);

public record CreateOnboardingTaskRequest(string Title, string Category, DateOnly? DueDate);

public record CreateOffboardingTaskRequest(string Title, string Category, DateOnly? DueDate);

public record RecordExitInterviewRequest(string Reason, string Feedback, bool RehireEligible, string Sentiment);

public record AssignSkillRequest(Guid SkillId, string Proficiency);

public record AddCertificationRequest(string Name, string? IssuingOrganization, DateOnly IssuedOn, DateOnly? ExpiresOn);
