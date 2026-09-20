using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCasesForEmployee;

public record GetEmployeeCasesForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeCaseDto>>;
