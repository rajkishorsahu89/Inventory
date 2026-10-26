using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public record DeleteDependentCommand(Guid DependentId) : IRequest;
