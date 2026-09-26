using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Employees;

// Mirror of EmployeeOffboardedEvent, opposite direction: lets ERP.Platform.Users
// react to a newly created employee by creating a login and emailing an invite,
// without HR knowing Users/roles/email exist. Only raised when the creator chose
// a role for this employee — most callers (e.g. bulk CSV import) don't, and no
// login/invite happens for them.
public record EmployeeInvitedEvent(Guid TenantId, Guid EmployeeId, string Email, string FirstName, string LastName, string RoleName) : IDomainEvent;
