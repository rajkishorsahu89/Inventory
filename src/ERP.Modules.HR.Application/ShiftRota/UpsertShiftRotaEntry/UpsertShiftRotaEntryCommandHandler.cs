using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Shifts;
using ERP.Modules.HR.Domain.ShiftRota;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftRota.UpsertShiftRotaEntry;

public class UpsertShiftRotaEntryCommandHandler : IRequestHandler<UpsertShiftRotaEntryCommand, Guid>
{
    private readonly IShiftRotaRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IShiftReadService _shiftReadService;
    private readonly INotificationService _notifications;
    private readonly IEmailSender _emailSender;

    public UpsertShiftRotaEntryCommandHandler(
        IShiftRotaRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        IEmployeeReadService employeeReadService,
        IShiftReadService shiftReadService,
        INotificationService notifications,
        IEmailSender emailSender)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _employeeReadService = employeeReadService;
        _shiftReadService = shiftReadService;
        _notifications = notifications;
        _emailSender = emailSender;
    }

    public async Task<Guid> Handle(UpsertShiftRotaEntryCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByEmployeeAndDate(request.EmployeeId, request.Date, cancellationToken);
        bool isNew = existing is null;

        if (existing is not null)
        {
            existing.UpdateShift(request.ShiftId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return existing.Id;
        }

        var entry = ShiftRotaEntry.Create(_tenantContext.TenantId, request.EmployeeId, request.ShiftId, request.Date);
        await _repository.Add(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Notify and email the employee on new assignment — best-effort; never rolls back the save
        if (isNew)
            await NotifyEmployee(request, cancellationToken);

        return entry.Id;
    }

    private async Task NotifyEmployee(UpsertShiftRotaEntryCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken);
            if (employee is null) return;

            var shifts = await _shiftReadService.GetAll(cancellationToken);
            var shift = shifts.FirstOrDefault(s => s.Id == request.ShiftId);
            var shiftLabel = shift is not null
                ? $"{shift.Name} ({shift.StartTime:hh\\:mm tt} – {shift.EndTime:hh\\:mm tt})"
                : "your assigned shift";

            var dateLabel = request.Date.ToString("dddd, d MMM yyyy");

            // In-app notification
            var userId = await _employeeReadService.GetUserId(request.EmployeeId, cancellationToken);
            if (userId is not null)
            {
                await _notifications.Create(
                    _tenantContext.TenantId,
                    userId.Value,
                    "Shift assigned",
                    $"You have been assigned {shiftLabel} on {dateLabel}.",
                    "/my-attendance",
                    NotificationCategory.ShiftRotaAssigned,
                    cancellationToken);
            }

            // Email
            var html = $"""
                <p>Hi {employee.FirstName},</p>
                <p>A shift has been assigned to you:</p>
                <table style="border-collapse:collapse;margin:16px 0;">
                  <tr><td style="padding:4px 12px 4px 0;color:#6b7280;font-size:13px;">Date</td><td style="padding:4px 0;font-size:13px;font-weight:600;">{dateLabel}</td></tr>
                  <tr><td style="padding:4px 12px 4px 0;color:#6b7280;font-size:13px;">Shift</td><td style="padding:4px 0;font-size:13px;font-weight:600;">{shiftLabel}</td></tr>
                </table>
                <p style="color:#6b7280;font-size:13px;">Log in to the ERP to view your full schedule.</p>
                """;

            await _emailSender.SendAsync(
                employee.Email,
                $"Shift assigned – {dateLabel}",
                html,
                cancellationToken,
                context: "shift-rota.assigned");
        }
        catch
        {
            // Never let notification/email failure surface as an API error
        }
    }
}
