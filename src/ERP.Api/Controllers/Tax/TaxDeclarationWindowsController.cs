using System.Security.Claims;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.Tax.Application.TaxDeclarationWindows;
using ERP.Modules.Tax.Application.TaxDeclarationWindows.CloseDeclarationWindow;
using ERP.Modules.Tax.Application.TaxDeclarationWindows.GetActiveWindow;
using ERP.Modules.Tax.Application.TaxDeclarationWindows.GetAllWindows;
using ERP.Modules.Tax.Application.TaxDeclarationWindows.OpenDeclarationWindow;
using ERP.Modules.Tax.Application.TaxDeclarationWindows.UpdateDeclarationWindow;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ERP.Api.Controllers.Tax;

[ApiController]
[Route("api/tax/declaration-windows")]
[Authorize]
[RequireModule("TAX")]
public class TaxDeclarationWindowsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITenantContext _tenantContext;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly INotificationService _notificationService;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplateService;
    private readonly string _webBaseUrl;

    public TaxDeclarationWindowsController(
        IMediator mediator,
        ITenantContext tenantContext,
        IEmployeeReadService employeeReadService,
        INotificationService notificationService,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplateService,
        IConfiguration configuration)
    {
        _mediator = mediator;
        _tenantContext = tenantContext;
        _employeeReadService = employeeReadService;
        _notificationService = notificationService;
        _emailSender = emailSender;
        _emailTemplateService = emailTemplateService;
        _webBaseUrl = configuration["Frontend:WebBaseUrl"] ?? "http://localhost:4200";
    }

    [HttpGet]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<ActionResult<IReadOnlyList<TaxDeclarationWindowDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAllWindowsQuery(), cancellationToken));

    [HttpGet("active/{fyYear:int}")]
    [RequirePermission("ESS.View")]
    public async Task<ActionResult<TaxDeclarationWindowDto?>> GetActive(int fyYear, CancellationToken cancellationToken)
    {
        var window = await _mediator.Send(new GetActiveWindowQuery(fyYear), cancellationToken);
        return window is null ? NoContent() : Ok(window);
    }

    [HttpPost]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<ActionResult<TaxDeclarationWindowDto>> Open(OpenDeclarationWindowRequest body, CancellationToken cancellationToken)
    {
        var currentUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        var startsAt = body.StartsAt.ToUniversalTime();
        var endsAt = body.EndsAt.ToUniversalTime();
        var windowId = await _mediator.Send(new OpenDeclarationWindowCommand(body.FinancialYearStartYear, currentUserId, startsAt, endsAt), cancellationToken);

        var fyLabel = $"{body.FinancialYearStartYear}-{(body.FinancialYearStartYear + 1) % 100:D2}";
        var periodLabel = $"{body.StartsAt:dd MMM yyyy} – {body.EndsAt:dd MMM yyyy}";
        await SendWindowNotifications(_tenantContext.TenantId, fyLabel, periodLabel, cancellationToken);

        var dto = await _mediator.Send(new GetAllWindowsQuery(), cancellationToken);
        return Ok(dto.FirstOrDefault(w => w.Id == windowId));
    }

    [HttpPatch("{id:guid}")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateDeclarationWindowRequest body, CancellationToken cancellationToken)
    {
        var startsAt = body.StartsAt.ToUniversalTime();
        var endsAt = body.EndsAt.ToUniversalTime();
        await _mediator.Send(new UpdateDeclarationWindowCommand(id, startsAt, endsAt), cancellationToken);

        var fyLabel = $"{body.FinancialYearStartYear}-{(body.FinancialYearStartYear + 1) % 100:D2}";
        var periodLabel = $"{body.StartsAt:dd MMM yyyy} – {body.EndsAt:dd MMM yyyy}";
        await SendWindowExtendedNotifications(_tenantContext.TenantId, fyLabel, periodLabel, body.EndsAt, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("TaxDeclaration.Manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        var currentUserId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        await _mediator.Send(new CloseDeclarationWindowCommand(id, currentUserId), cancellationToken);
        return NoContent();
    }

    private async Task SendWindowNotifications(Guid tenantId, string fyLabel, string periodLabel, CancellationToken ct)
    {
        var employees = await _employeeReadService.GetAll(ct);
        var active = employees.Where(e => e.Status == "Active").ToList();

        foreach (var employee in active.Where(e => e.UserId.HasValue))
        {
            await _notificationService.Create(
                tenantId,
                employee.UserId!.Value,
                $"Tax declaration window open for FY {fyLabel}",
                $"The window is open from {periodLabel}. Submit your investment declarations in My Tax Declaration.",
                "/ess/my-tax-declaration",
                NotificationCategory.TaxDeclarationWindowOpened,
                ct);
        }

        foreach (var employee in active.Where(e => !string.IsNullOrEmpty(e.Email)))
        {
            var (empSubject, empBody) = await _emailTemplateService.Render(
                tenantId, EmailTemplateCatalog.TaxDeclarationReminder,
                new Dictionary<string, string>
                {
                    ["FirstName"] = employee.FirstName,
                    ["FyLabel"] = fyLabel,
                    ["LoginUrl"] = $"{_webBaseUrl}/ess/my-tax-declaration"
                },
                ct);
            await _emailSender.SendAsync(employee.Email, empSubject, empBody, ct, context: "tax.declaration_window_opened");
        }
    }

    private async Task SendWindowExtendedNotifications(Guid tenantId, string fyLabel, string periodLabel, DateTime newEndsAt, CancellationToken ct)
    {
        var employees = await _employeeReadService.GetAll(ct);
        var active = employees.Where(e => e.Status == "Active").ToList();

        foreach (var employee in active.Where(e => e.UserId.HasValue))
        {
            await _notificationService.Create(
                tenantId,
                employee.UserId!.Value,
                $"Tax declaration window updated for FY {fyLabel}",
                $"The declaration window schedule has been updated to {periodLabel}. Make sure to submit before {newEndsAt:dd MMM yyyy}.",
                "/ess/my-tax-declaration",
                NotificationCategory.TaxDeclarationWindowOpened,
                ct);
        }

        foreach (var employee in active.Where(e => !string.IsNullOrEmpty(e.Email)))
        {
            var (empSubject, empBody) = await _emailTemplateService.Render(
                tenantId, EmailTemplateCatalog.TaxDeclarationReminder,
                new Dictionary<string, string>
                {
                    ["FirstName"] = employee.FirstName,
                    ["FyLabel"] = fyLabel,
                    ["LoginUrl"] = $"{_webBaseUrl}/ess/my-tax-declaration"
                },
                ct);
            await _emailSender.SendAsync(employee.Email, empSubject, empBody, ct, context: "tax.declaration_window_updated");
        }
    }
}

public record OpenDeclarationWindowRequest(int FinancialYearStartYear, DateTime StartsAt, DateTime EndsAt);
public record UpdateDeclarationWindowRequest(int FinancialYearStartYear, DateTime StartsAt, DateTime EndsAt);
