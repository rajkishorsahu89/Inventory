using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public record UpdateDependentCommand(
    Guid DependentId,
    string Name,
    string Relationship,
    DateOnly? DateOfBirth,
    string? Gender) : IRequest;
