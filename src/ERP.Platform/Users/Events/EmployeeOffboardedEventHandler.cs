using ERP.Modules.HR.Domain.Employees;
using ERP.Platform.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Users.Events;

// Second real consumer of the domain-event pattern (alongside Benefits' PF
// opt-out): reacts to HR offboarding an employee by deactivating their platform
// login, if they had one — UserId is only set once an admin links ESS access via
// Employee.LinkUser. Before this, an offboarded employee's User row (and any
// customer-org permissions it carried) stayed active indefinitely; nothing
// deactivated it automatically, which is a real access-hygiene gap for a departed
// employee's login to sit in silently.
public class EmployeeOffboardedEventHandler : INotificationHandler<EmployeeOffboardedEvent>
{
    private readonly PlatformDbContext _db;

    public EmployeeOffboardedEventHandler(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task Handle(EmployeeOffboardedEvent notification, CancellationToken cancellationToken)
    {
        if (notification.UserId is null)
            return;

        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == notification.UserId, cancellationToken);
        if (user is null || !user.IsActive)
            return;

        user.Deactivate();
        await _db.SaveChangesAsync(cancellationToken);
    }
}
