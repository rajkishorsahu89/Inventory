using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCases;

public record GetEmployeeCasesQuery : IRequest<IReadOnlyList<EmployeeCaseDto>>;
