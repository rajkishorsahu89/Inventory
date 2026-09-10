using MediatR;

namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public record AddPriorEmploymentCommand(
    Guid EmployeeId,
    string CompanyName,
    string JobTitle,
    DateOnly StartDate,
    DateOnly? EndDate) : IRequest<Guid>;
