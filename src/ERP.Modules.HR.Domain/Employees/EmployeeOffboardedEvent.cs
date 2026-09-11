using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Employees;

// Lets other modules react to an offboarding without HR knowing they exist or
// calling into them directly. Two real consumers today: Benefits (opts the
// employee out of PF) and ERP.Platform.Users (deactivates the linked login, if
// any — UserId is only set once an admin links ESS access via Employee.LinkUser).
public record EmployeeOffboardedEvent(Guid TenantId, Guid EmployeeId, Guid? UserId) : IDomainEvent;
