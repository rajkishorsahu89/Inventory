using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetEmployeeCase;

public record GetEmployeeCaseQuery(Guid Id) : IRequest<EmployeeCaseDto?>;
