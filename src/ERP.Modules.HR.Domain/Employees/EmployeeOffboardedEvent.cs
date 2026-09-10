using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Employees;

// First real consumer of the in-process domain-event pattern: lets other modules
// (starting with Benefits, see EmployeeOffboardedEventHandler) react to an
// offboarding without HR knowing they exist or calling into them directly.
public record EmployeeOffboardedEvent(Guid TenantId, Guid EmployeeId) : IDomainEvent;
