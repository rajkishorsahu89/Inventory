using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Platform.Users.Events;

// Mirror of EmployeeOffboardedEventHandler, opposite direction: reacts to HR
// creating an employee with a role picked by creating the platform User and
// emailing the invite — HR raises the event without knowing Users, roles, or
// email exist. Deliberately doesn't write UserId back onto the Employee record
// (Platform has no access to HR's Infrastructure/DbContext — see
// ERP.Platform.csproj's comment on why); an admin links the two via the
// existing "Link User" action once the invite has gone out.
public class EmployeeInvitedEventHandler : INotificationHandler<EmployeeInvitedEvent>
{
    private readonly IUserService _userService;

    public EmployeeInvitedEventHandler(IUserService userService)
    {
        _userService = userService;
    }

    public Task Handle(EmployeeInvitedEvent notification, CancellationToken cancellationToken)
        => _userService.InviteEmployee(
            notification.TenantId, notification.Email, notification.FirstName, notification.LastName, notification.RoleName, cancellationToken);
}
