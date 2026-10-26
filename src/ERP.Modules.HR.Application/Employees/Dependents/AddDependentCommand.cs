using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public record AddDependentCommand(
    Guid EmployeeId,
    string Name,
    string Relationship,
    DateOnly? DateOfBirth,
    string? Gender) : IRequest<Guid>;
