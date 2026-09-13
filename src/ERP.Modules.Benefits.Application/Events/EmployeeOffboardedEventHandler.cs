using ERP.Modules.Benefits.Domain.PfProfiles;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.Benefits.Application.Events;

// Reacts to HR offboarding an employee by closing out their PF enrolment, so an
// offboarded employee's profile doesn't stay PfApplicable forever. Before domain
// events this either meant HR.Application calling directly into Benefits (the
// coupling this feature exists to avoid) or, as before this handler existed, not
// happening at all.
public class EmployeeOffboardedEventHandler : INotificationHandler<EmployeeOffboardedEvent>
{
    private readonly IEmployeePfProfileRepository _pfProfileRepository;
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeOffboardedEventHandler(IEmployeePfProfileRepository pfProfileRepository, IUnitOfWork unitOfWork)
    {
        _pfProfileRepository = pfProfileRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(EmployeeOffboardedEvent notification, CancellationToken cancellationToken)
    {
        var profile = await _pfProfileRepository.GetActiveByEmployeeId(notification.EmployeeId, cancellationToken);
        if (profile is null || !profile.PfApplicable)
            return;

        profile.OptOut(DateOnly.FromDateTime(DateTime.UtcNow));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
