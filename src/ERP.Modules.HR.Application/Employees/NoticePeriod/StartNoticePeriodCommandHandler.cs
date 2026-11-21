using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.NoticePeriod;

public class StartNoticePeriodCommandHandler : IRequestHandler<StartNoticePeriodCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ITenantContext _tenantContext;
    private readonly INotificationService _notifications;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplates;

    public StartNoticePeriodCommandHandler(
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        IEmployeeReadService employeeReadService,
        ITenantContext tenantContext,
        INotificationService notifications,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplates)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _employeeReadService = employeeReadService;
        _tenantContext = tenantContext;
        _notifications = notifications;
        _emailSender = emailSender;
        _emailTemplates = emailTemplates;
    }

    public async Task Handle(StartNoticePeriodCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.StartNoticePeriod(request.ResignationDate, request.NoticePeriodDays);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await NotifyEmployee(request, cancellationToken);
    }

    private async Task NotifyEmployee(StartNoticePeriodCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken);
            if (employee is null) return;

            var lwd = request.ResignationDate.AddDays(request.NoticePeriodDays);
            var lwdLabel = lwd.ToString("d MMM yyyy");

            // In-app notification to the employee
            var userId = await _employeeReadService.GetUserId(request.EmployeeId, cancellationToken);
            if (userId is not null)
            {
                await _notifications.Create(
                    _tenantContext.TenantId,
                    userId.Value,
                    "Notice period recorded",
                    $"Your resignation has been recorded. Your last working day is {lwdLabel}.",
                    "/my-workspace",
                    NotificationCategory.NoticePeriodStarted,
                    cancellationToken);
            }

            // Email using the customisable template
            var (subject, body) = await _emailTemplates.Render(
                _tenantContext.TenantId,
                EmailTemplateCatalog.NoticePeriodStarted,
                new Dictionary<string, string>
                {
                    ["FirstName"]        = employee.FirstName,
                    ["ResignationDate"]  = request.ResignationDate.ToString("d MMM yyyy"),
                    ["NoticePeriodDays"] = request.NoticePeriodDays.ToString(),
                    ["LastWorkingDay"]   = lwdLabel,
                },
                cancellationToken);

            await _emailSender.SendAsync(employee.Email, subject, body, cancellationToken,
                context: EmailTemplateCatalog.NoticePeriodStarted);
        }
        catch
        {
            // Never surface notification/email failure as an API error
        }
    }
}
