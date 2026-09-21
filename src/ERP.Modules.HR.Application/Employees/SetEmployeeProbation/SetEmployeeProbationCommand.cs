using MediatR;

namespace ERP.Modules.HR.Application.Employees.SetEmployeeProbation;

public record SetEmployeeProbationCommand(Guid EmployeeId, DateOnly? ProbationEndDate) : IRequest;
