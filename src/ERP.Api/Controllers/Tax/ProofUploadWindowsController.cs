using System.Security.Claims;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.Tax.Application.ProofUploadWindows;
using ERP.Modules.Tax.Application.ProofUploadWindows.CloseProofUploadWindow;
using ERP.Modules.Tax.Application.ProofUploadWindows.GetActiveProofUploadWindow;
using ERP.Modules.Tax.Application.ProofUploadWindows.GetAllProofUploadWindows;
using ERP.Modules.Tax.Application.ProofUploadWindows.OpenProofUploadWindow;
using ERP.Modules.Tax.Application.ProofUploadWindows.UpdateProofUploadWindow;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Tax;

[ApiController]
[Route("api/tax/proof-upload-windows")]
[Authorize]
[RequireModule("TAX")]
public class ProofUploadWindowsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly INotificationService _notificationService;

    public ProofUploadWindowsController(
        IMediator mediator,
        ITenantContext tenantContext,
        IEmployeeReadService employeeReadService,
        INotificationService notificationService)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _employeeReadService = employeeReadService;
        _notificationService = notificationService;
    }

    [HttpGet]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<ActionResult<IReadOnlyList<ProofUploadWindowDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllProofUploadWindowsQuery(), cancellationToken));

    [HttpGet("active/{fyYear:int}")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<ProofUploadWindowDto?>> GetActive(int fyYear, CancellationToken cancellationToken)
    {
        var window = await _mediator.Send(new GetActiveProofUploadWindowQuery(fyYear), cancellationToken);
        return window is null ? NoContent() : Ok(window);
    }

    [HttpPost]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<ActionResult<ProofUploadWindowDto>> Open(OpenProofUploadWindowRequest body, CancellationToken cancellationToken)
    {
        var currentUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        var startsAt = body.StartsAt.ToUniversalTime();
        var endsAt = body.EndsAt.ToUniversalTime();
        var windowId = await _mediator.Send(new OpenProofUploadWindowCommand(body.FinancialYearStartYear, currentUserId, startsAt, endsAt), cancellationToken);

        var fyLabel = $"{body.FinancialYearStartYear}-{(body.FinancialYearStartYear + 1) % 100:D2}";
        var periodLabel = $"{body.StartsAt:dd MMM yyyy} – {body.EndsAt:dd MMM yyyy}";
        await SendWindowNotifications(_tenantContext.TenantId, fyLabel, periodLabel, cancellationToken);

        var all = await _mediator.Send(new GetAllProofUploadWindowsQuery(), cancellationToken);
        return Ok(all.FirstOrDefault(w => w.Id == windowId));
    }

    [HttpPatch("{id:guid}")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateProofUploadWindowRequest body, CancellationToken cancellationToken)
    {
        var startsAt = body.StartsAt.ToUniversalTime();
        var endsAt = body.EndsAt.ToUniversalTime();
        await _mediator.Send(new UpdateProofUploadWindowCommand(id, startsAt, endsAt), cancellationToken);

        var fyLabel = $"{body.FinancialYearStartYear}-{(body.FinancialYearStartYear + 1) % 100:D2}";
        var periodLabel = $"{body.StartsAt:dd MMM yyyy} – {body.EndsAt:dd MMM yyyy}";
        await SendWindowUpdatedNotifications(_tenantContext.TenantId, fyLabel, periodLabel, body.EndsAt, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        var currentUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        await _mediator.Send(new CloseProofUploadWindowCommand(id, currentUserId), cancellationToken);
        return NoContent();
    }

    private async Task SendWindowNotifications(Guid tenantId, string fyLabel, string periodLabel, CancellationToken ct)
    {
        var employees = await _employeeReadService.GetAll(ct);
        foreach (var emp in employees.Where(e => e.Status == "Active" && e.UserId.HasValue))
        {
            await _notificationService.Create(
                tenantId, emp.UserId!.Value,
                $"Proof upload window open for FY {fyLabel}",
                $"Upload your investment proof documents from {periodLabel}. Go to My Tax Declaration.",
                "/ess/my-tax-declaration",
                NotificationCategory.TaxDeclarationWindowOpened, ct);
        }
    }

    private async Task SendWindowUpdatedNotifications(Guid tenantId, string fyLabel, string periodLabel, DateTime newEndsAt, CancellationToken ct)
    {
        var employees = await _employeeReadService.GetAll(ct);
        foreach (var emp in employees.Where(e => e.Status == "Active" && e.UserId.HasValue))
        {
            await _notificationService.Create(
                tenantId, emp.UserId!.Value,
                $"Proof upload window updated for FY {fyLabel}",
                $"The proof upload window has been updated to {periodLabel}. Upload by {newEndsAt:dd MMM yyyy}.",
                "/ess/my-tax-declaration",
                NotificationCategory.TaxDeclarationWindowOpened, ct);
        }
    }
}

public record OpenProofUploadWindowRequest(int FinancialYearStartYear, DateTime StartsAt, DateTime EndsAt);
public record UpdateProofUploadWindowRequest(int FinancialYearStartYear, DateTime StartsAt, DateTime EndsAt);
